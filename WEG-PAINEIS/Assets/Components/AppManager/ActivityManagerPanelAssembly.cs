using Components.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TechDemo.EletricPanel;
using static TechDemo.EletricPanel.ValidateManager;

namespace Components.AppManager
{
	public class ActivityManagerPanelAssembly : ActivityManagerBase
	{
		[SerializeField] private ActivitySpawnerData activitySpawnerData;
		[SerializeField] private ActivitySpawnerController_EletricPanel activitySpawnerController;

		public struct ComponentsResult
		{
			public int totalComp;
			public List<string> incorrectComps;

            public ComponentsResult(int totalComp, List<string> incorrectComps)
            {
                this.totalComp = totalComp;
                this.incorrectComps = incorrectComps;
            }
        }
		public delegate void ActionActivityResult(ComponentsResult components, ComponentsResult cables, float totalTimer);
		public static event ActionActivityResult OnShowResult = delegate { };

        public static event Action<string, float, int, int, int, int, List<string>, List<string>> OnFinishPanelAssemblyActivity = delegate { };
		public static event Action<PanelAssemblyActivityContentDTI> OnReceiveActivity = delegate { };
		public static event Action<bool> OnResultVisibility = delegate { };

		private PanelAssemblyActivityContentDTI nextActivity;

		private bool waitingForNextInput;
		public static bool ActivityIsRunning;
		public static EvaluationMode EvaluationMode = EvaluationMode.PRACTICE;

		private bool isOfflineMode = false;

		protected override void Start()
		{
			ActivityIsRunning = false;
			waitingForNextInput = false;

			base.Start();
			OnResultVisibility?.Invoke(false);
		}

		public override void ReceiveActivity(ActivityContentBaseDTI activityContentDTI)
		{
			PanelAssemblyActivityContentDTI activity = activityContentDTI as PanelAssemblyActivityContentDTI;
			if (currentActivity != null && activity.activityId == currentActivity.activityId)
			{
				return;
			}
			if (ActivityIsRunning || waitingForNextInput)
			{
				nextActivity = activity;
				finishActivityModelVisibility?.Raise(false);
				nextActivityModelVisibility?.Raise(true);
				InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.prontoParaProximaAtividade);
				return;
			}
			isOfflineMode = false;

			ComponentPlacementTracker.ResetPlacedComponents();

			finishActivityModelVisibility?.Raise(true);
			nextActivityModelVisibility?.Raise(false);
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.atividadeEmAndamento);

			ActivitySpawnerController_EletricPanel.CurrentActivity = activitySpawnerData.ActivityConjuntData.Where(x => x.activityId
				== activityContentDTI.activityId).FirstOrDefault().activity;
			activitySpawnerController.SetMode((int)activity.evaluationMode);
			activitySpawnerController.InitActivity();

			base.ReceiveActivity(activityContentDTI);

			AppManager.IsPaused = false;
			ActivityIsRunning = true;
			waitingForNextInput = true;

			OnReceiveActivity?.Invoke(activity);
            OnResultVisibility?.Invoke(false);

            EvaluationMode = activity.evaluationMode;
		}

		[Button("Next activity")]
		public void NextActivity()
		{
			if (nextActivity == null || ActivityIsRunning)
				return;

			waitingForNextInput = false;

			var act = nextActivity;
			ReceiveActivity(act);
			nextActivity = null;
		}

		public void JustStart()
		{
			isOfflineMode = true;
			isRunningExercise = true;
			ActivityIsRunning = true;
			EvaluationMode = (EvaluationMode)(int)ActivitySpawnerController_EletricPanel.CurrentActivityMode;
			activitySpawnerController.InitActivity();
		}

		[Button("Try finish")]
		public override void TryFinish()
		{
			if (!isRunningExercise || !ActivityIsRunning)
				return;

			Validate(EvaluationMode == EvaluationMode.PRACTICE);

			waitingForNextInput = true;
			AppManager.IsPaused = false;
			timerController?.StopTimer();
			ActivityIsRunning = false;

			ComponentsResult componentsResult = new ComponentsResult(correctParts.Count + incorrectParts.Count, incorrectParts);
			ComponentsResult cablesResult = new ComponentsResult(correctConnections.Count + incorrectConnections.Count, incorrectConnections.Select(x => $"{x.Item1} - {x.Item2}").ToList());
			OnShowResult?.Invoke(componentsResult, cablesResult, timerController.GetCurrentTime);
			OnResultVisibility?.Invoke(true);

			if (isOfflineMode)
			{
				return;
			}

			OnFinishPanelAssemblyActivity?.Invoke(activityId, timerController != null ? timerController.GetCurrentTime : 0,
				correctParts.Count, correctConnections.Count,
				incorrectParts.Count, incorrectConnections.Count,
				incorrectParts, incorrectConnections.Select(x => $"{x.Item1} - {x.Item2}").ToList());

			//activityModelsVisibility?.Raise(false);
			finishActivityModelVisibility?.Raise(false);
			nextActivityModelVisibility?.Raise(false);
			InfoPanel.Instance.ReceiveMessage(InfoPanel.MessageType.enviandoResposta);
		}
	}
}