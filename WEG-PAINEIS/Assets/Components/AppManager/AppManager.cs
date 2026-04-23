using Components.Data.Model;
using FMSolution.FMETP;
using FMSolution.FMNetwork;
using ScriptableObjectArchitecture;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Components.AppManager
{
	public class DTIResponse
	{
		public DataType dataType;
		public string data;
	}

	public abstract class AppManager : MonoBehaviour
	{
		[SerializeField] private FMNetworkManager networkManager;
		[SerializeField] private GameViewEncoder vrGameViewEncoder;
		[SerializeField] protected ActivityManagerBase activityManager;
		[Space]
		[SerializeField] private TextMeshProUGUI loginText;
		[SerializeField] private GameObject keyboard;
		[Space]
		[SerializeField] private bool waitForResponse = true;
		[SerializeField] private float coroutineInterval = 5;
		[SerializeField] private float minTimeBetweenActivities;
		[Space]
		[SerializeField] private float disconnectVerificationInterval = 8;
		[SerializeField] private int reconnectionTriesLimit = 3;
		[Space]
		//[SerializeField] private OVRScreenFade screenFade;
		[SerializeField] private BoolGameEvent offlineBoolGameEvent;
		[SerializeField] private BoolGameEvent activityModelsVisibility;
		[SerializeField] private TimerController timer;

		protected bool isInitialized;
		protected bool isInActivity;
		protected bool isConnected;
		protected bool hasReconnected;
		protected LoginDTI _loginCredentials;
		protected string ipAddress;
		protected List<DTIResponse> dataReturns;
		protected IEnumerator VerifyReconnectionCoroutineInstance;
		protected int currentReconnectionTry;
		protected GameViewEncoder gameViewEncoder;
		protected Dictionary<string, DataType> justReceived;

		//<IsPaused>
		public static event Action<bool> OnPauseEvent = delegate { };
		public static bool IsPaused;

		protected string scoreToSend;

		[Button("Login")]
		public virtual void Login()
		{
			RequestAuthorization("1");
		}

		#region Initialization
		private void Awake()
		{
			gameViewEncoder = vrGameViewEncoder;
			dataReturns = new List<DTIResponse>();
			justReceived = new();
			networkManager.OnReceivedStringDataEvent.AddListener(OnReceivedStringData);
			networkManager.OnFoundServerEvent.AddListener(OnFoundServer);
			networkManager.OnLostServerEvent.AddListener(OnLostServer);
			activityManager.OnFinishActivity += SendActivityScoreUpdate;
		}

		protected virtual IEnumerator Start()
		{
			//ManageStream(false);
			keyboard.SetActive(false);
			_loginCredentials = new()
			{
				employeeId = "",
				isClientAuthorized = false
			};
			InitializeConnection();

			yield return new WaitForSeconds(2);
			if (!isConnected && InfoPanel.Instance)
				InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.conectandoSupervisor);
			ManageStream(false);
		}

		protected void InitializeConnection()
		{
			networkManager.Action_InitAsClient();
			StartCoroutine(InitializationCheck());
		}

		private IEnumerator InitializationCheck()
		{
			while (!isInitialized)
			{
				isInitialized = networkManager.Initialised;
				yield return null;
			}
			ipAddress = networkManager.ReadLocalIPAddress;
			Debug.Log(ipAddress);
			yield return null;
		}
		#endregion
		#region Connection stuff
		private void OnFoundServer(string serverIp)
		{
			Debug.Log("Found server");
			isConnected = true;
			if (!_loginCredentials.isClientAuthorized)
			{
				InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.insiraOCodigo);
				keyboard.SetActive(true);
			}
			else
			{
				_loginCredentials.isAlreadyRunning = isInActivity;
				hasReconnected = false;
				if (VerifyReconnectionCoroutineInstance != null)
					StopCoroutine(VerifyReconnectionCoroutineInstance);
				VerifyReconnectionCoroutineInstance = VerifyReconnectionCoroutine();
				StartCoroutine(VerifyReconnectionCoroutineInstance);
			}
		}

		private void OnLostServer(string serverIp)
		{
			if (VerifyReconnectionCoroutineInstance != null)
			{
				StopCoroutine(VerifyReconnectionCoroutineInstance);
				VerifyReconnectionCoroutineInstance = null;
			}
			isConnected = false;
			if (!_loginCredentials.isClientAuthorized)
			{
				//keyboard.SetActive(false);
			}
			timer.StopTimer();
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.conectandoSupervisor);
			activityModelsVisibility?.Raise(false);
			ManageStream(false);
		}

		private IEnumerator VerifyReconnectionCoroutine()
		{
			currentReconnectionTry = 0;
			while (!hasReconnected && currentReconnectionTry < reconnectionTriesLimit)
			{
				currentReconnectionTry++;
				RequestAuthorization(_loginCredentials.employeeId, true);
				yield return new WaitForSeconds(disconnectVerificationInterval);
			}
			VerifyReconnectionCoroutineInstance = null;
			if (currentReconnectionTry == reconnectionTriesLimit)
			{
				OnLostServer(null);
				OnFoundServer(null);
			}
		}

		private void OnApplicationPause(bool pause)
		{
			if (pause)
				networkManager.Action_Close();
			else
				InitializeConnection();
		}

		private void OnReceivedStringData(string data)
		{
			DTI dti = JsonUtility.FromJson<DTI>(data);
			if (dti == null || dti == default/* || hasEvaluationFinished*/)
				return;
			switch (dti.dataType)
			{
				case DataType.ActivityContent:
				case DataType.PaintingContent:
				case DataType.MotorContent:
				case DataType.TerminalPlateContent:
					if (justReceived.ContainsKey(dti.clientIPAddress) && justReceived[dti.clientIPAddress] == dti.dataType)
						return;
					ManageJustReceived(dti.clientIPAddress, dti.dataType);
					ManageActivityContent(dti);
					break;
				case DataType.Login:
					ManageLogin(dti);
					break;
				case DataType.StreamRequest:
					ManageStreamRequest(dti);
					break;
				case DataType.CameraChangeRequest:
					ManageCameraChangeRequest(dti);
					break;
				case DataType.EvaluationStatus:
					ManageEvaluationStatus(dti);
					break;
				case DataType.EvaluationFinished:
					//if (!activityManager.IsRunningExercise)
					/*StartCoroutine(*/ManageFinishedEvaluation()/*)*/;
					break;
				case DataType.GeneralStatus:
					if (_loginCredentials.isClientAuthorized)
					{
						RequestAuthorization(_loginCredentials.employeeId);
						SendEvaluationStatusDTI();
					}
					break;
				case DataType.ReceivedResponse:
					if (waitForResponse)
						ManageResponse(dti);
					return;
			}
			if (!waitForResponse)
				return;
			SendDTI(JsonUtility.ToJson(new DTI()
			{
				dataType = DataType.ReceivedResponse,
				data = JsonUtility.ToJson(new ReceivedDTI() { dataType = dti.dataType }),
				clientIPAddress = ipAddress
			}));
		}

		private void ManageJustReceived(string clientIPAddress, DataType dataType)
		{
			justReceived.Add(clientIPAddress, dataType);
			StartCoroutine(RemoveJustReceivedCoroutine(clientIPAddress, dataType));
		}

		private IEnumerator RemoveJustReceivedCoroutine(string ipAddress, DataType dataType)
		{
			yield return new WaitForSeconds(minTimeBetweenActivities);
			if (justReceived.ContainsKey(ipAddress) && justReceived[ipAddress] == dataType)
				justReceived.Remove(ipAddress);
		}
		#endregion
		#region Received data
		private void ManageFinishedEvaluation()
		{
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.atividadeFinalizada);
		}

		private void ManageEvaluationStatus(DTI dti)
		{
			EvaluationStatusDTI evaluationStatusDTI = JsonUtility.FromJson<EvaluationStatusDTI>(dti.data);
			if (evaluationStatusDTI == null || evaluationStatusDTI == default)
				return;
			dti.clientIPAddress = ipAddress;
			SendDTI(JsonUtility.ToJson(dti));
			if (!evaluationStatusDTI.status)
			{
				Pause();
			}
			else
			{
				UnPause();
			}
		}

		[ContextMenu("Pause")]
		private void Pause()
		{
			isInActivity = false;
			IsPaused = true;

			activityManager.PauseActivity(!IsPaused);
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.aguardandoAtividade);
			timer.StopTimer();
			OnPauseEvent?.Invoke(true);
		}

		[ContextMenu("UnPause")]
		private void UnPause()
		{
			IsPaused = false;

			activityManager.PauseActivity(!IsPaused);
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.atividadeEmAndamento);
			timer.Unpause();
			OnPauseEvent?.Invoke(false);
		}

		protected virtual void ManageActivityContent(DTI dti)
		{
			PanelAssemblyActivityContentDTI activityContentDTI = Newtonsoft.Json.JsonConvert.DeserializeObject<PanelAssemblyActivityContentDTI>(dti.data);
			if (activityContentDTI == null || activityContentDTI == default)
				return;
			isInActivity = true;
			activityManager.ReceiveActivity(activityContentDTI);
		}

		private void ManageLogin(DTI dti)
		{
			LoginDTI loginDTI = JsonUtility.FromJson<LoginDTI>(dti.data);
			if (loginDTI == null || loginDTI == default || (hasReconnected && _loginCredentials.isClientAuthorized))
				return;
			if (loginDTI.isClientAuthorized)
			{
				StartCoroutine(ManageLoginMessages());
				hasReconnected = true;
				if (VerifyReconnectionCoroutineInstance != null)
				{
					StopCoroutine(VerifyReconnectionCoroutineInstance);
					VerifyReconnectionCoroutineInstance = null;
					DTI evaluationStatusDti = new()
					{
						dataType = DataType.EvaluationStatus,
						clientIPAddress = ipAddress,
						data = JsonUtility.ToJson(new EvaluationStatusDTI() { status = activityManager.IsRunningExercise })
					};
					SendDTI(JsonUtility.ToJson(evaluationStatusDti));
				}
				offlineBoolGameEvent?.Raise(false);
				activityModelsVisibility?.Raise(activityManager.IsRunningExercise);
				//InfoPanel.Instance.ReceiveMessage(activityManager.IsRunningExercise ? InfoPanel.MessageType.atividadeEmAndamento : InfoPanel.MessageType.aguardandoAtividade);
				if (activityManager.IsRunningExercise)
					timer.Unpause();
			}
			_loginCredentials.isClientAuthorized = loginDTI.isClientAuthorized;
		}

		[ContextMenu("Send evaluation status")]
		private void SendEvaluationStatusDTI()
		{
			DTI evaluationStatusDti = new()
			{
				dataType = DataType.EvaluationStatus,
				clientIPAddress = ipAddress,
				data = JsonUtility.ToJson(new EvaluationStatusDTI() { status = activityManager.IsRunningExercise })
			};
			SendDTI(JsonUtility.ToJson(evaluationStatusDti));
		}

		private IEnumerator ManageLoginMessages()
		{
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.conectado);
			yield return new WaitForSeconds(2);
			InfoPanel.Instance.ReceiveMessage(isInActivity ? InfoPanel.MessageType.atividadeEmAndamento : InfoPanel.MessageType.aguardandoAtividade);
		}

		private void ManageStreamRequest(DTI dti)
		{
			StreamRequestDTI streamRequestDTI = JsonUtility.FromJson<StreamRequestDTI>(dti.data);
			if (streamRequestDTI == null || streamRequestDTI == default)
				return;
			ManageStream(streamRequestDTI.start);
		}

		protected void ManageStream(bool stream)
		{
			if (stream)
			{
				gameViewEncoder.enabled = true;
			}
			else if (gameViewEncoder.enabled)
			{
				gameViewEncoder.enabled = false;
			}
		}

		private void ManageCameraChangeRequest(DTI dti)
		{
			CameraChangeRequestDTI cameraChangeRequestDTI = JsonUtility.FromJson<CameraChangeRequestDTI>(dti.data);
			if (cameraChangeRequestDTI == null || cameraChangeRequestDTI == default)
				return;
		}

		private void ManageResponse(DTI dti)
		{
			ReceivedDTI receivedDTI = JsonUtility.FromJson<ReceivedDTI>(dti.data);
			if (receivedDTI == null || receivedDTI == default)
				return;
			DTIResponse result = dataReturns.Where(d => d.dataType == receivedDTI.dataType).FirstOrDefault();
			if (result == null || result == default)
				return;
			dataReturns.Remove(result);
			if (result.dataType == DataType.StatorEvaluationRevision)
			{
				SendDTI(scoreToSend);
			}
		}
		#endregion
		#region Send data
		public void SendActivityScoreUpdate(string activityId, int hits, int misses, float timeSpent)
		{
			scoreToSend = JsonUtility.ToJson(new DTI()
			{
				dataType = DataType.ActivityScore,
				data = JsonUtility.ToJson(new ActivityScoreUpdateDTI()
				{
					score = new Score()
					{
						hits = hits,
						misses = misses,
						timeSpent = timeSpent
					},
					activityId = activityId
				}),
				clientIPAddress = ipAddress
			});
			SendDTI(JsonUtility.ToJson(new DTI()
			{
				dataType = DataType.ActivityScore,
				data = JsonUtility.ToJson(new ActivityScoreUpdateDTI()
				{
					score = new Score()
					{
						hits = hits,
						misses = misses,
						timeSpent = timeSpent
					}
				}),
				clientIPAddress = ipAddress
			}));
		}

		[ContextMenu("Request Aut")]
		public void KeyboardReturn()
		{
			_loginCredentials.isAlreadyRunning = false;
			RequestAuthorization(loginText.text);
		}

		protected void RequestAuthorization(string employeeId, bool reconnect = false)
		{
			if (_loginCredentials == null)
				_loginCredentials = new LoginDTI() { isClientAuthorized = false };
			_loginCredentials.employeeId = employeeId;
			SendDTI(JsonUtility.ToJson(new DTI() { dataType = reconnect ? DataType.Reconnect : DataType.Login, data = JsonUtility.ToJson(_loginCredentials), clientIPAddress = ipAddress }));
		}

		protected void SendDTI(string data)
		{
			networkManager.SendToServerReliable(data);
			if (!waitForResponse || JsonUtility.FromJson<DTI>(data).dataType == DataType.ReceivedResponse)
				return;
			DTIResponse dtiResponse = new()
			{
				data = data,
				dataType = JsonUtility.FromJson<DTI>(data).dataType
			};
			dataReturns.Add(dtiResponse);
			try
			{
				StartCoroutine(VerifyReturnCoroutine(dtiResponse));
			}
			catch (System.Exception e)
			{
				Debug.Log($"{e.Message} - {name} - {e.StackTrace}");
			}
		}

		protected IEnumerator VerifyReturnCoroutine(DTIResponse responseToValidade)
		{
			bool keepTrying = true;
			while (keepTrying)
			{
				yield return new WaitForSeconds(coroutineInterval);
				if (!dataReturns.Contains(responseToValidade))
					keepTrying = false;
				else
					networkManager.SendToServerReliable(responseToValidade.data);
			}
		}
		#endregion

		protected virtual void OnDestroy()
		{
			networkManager.OnReceivedStringDataEvent.RemoveListener(OnReceivedStringData);
			networkManager.OnFoundServerEvent.RemoveListener(OnFoundServer);
			networkManager.OnLostServerEvent.RemoveListener(OnLostServer);
			activityManager.OnFinishActivity -= SendActivityScoreUpdate;
			StopAllCoroutines();
		}
	}
}