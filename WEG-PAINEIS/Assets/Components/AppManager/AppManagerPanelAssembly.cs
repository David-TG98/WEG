using Components.Data.Model;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Components.AppManager
{
	public class AppManagerPanelAssembly : AppManager
	{
		[Button("Login")]
		public override void Login()
		{
			RequestAuthorization("1");
		}

		protected override IEnumerator Start()
		{
			StartCoroutine(base.Start());
			yield return new WaitForEndOfFrame();
			ActivityManagerPanelAssembly.OnFinishPanelAssemblyActivity += ActivityManagerPanelAssembly_OnFinishPanelAssemblyActivity;
		}

		private void ActivityManagerPanelAssembly_OnFinishPanelAssemblyActivity(string activityId, float time,
			int correctPartQuantity, int correctConnectionQuantity, int incorrectPartQuantity, int incorrectConnectionQuantity,
			List<string> incorrectParts,
			List<string> incorrectConnections)
		{
			PanelAssemblyActivityScoreUpdateDTI pa = new()
			{
				activityId = activityId,
				timeSpent = time,
				gradeSymbol = "0",
				correctPartQuantity = correctPartQuantity,
				correctConnectionQuantity = correctConnectionQuantity,
				incorrectPartQuantity = incorrectPartQuantity,
				incorrectConnectionQuantity = incorrectConnectionQuantity,
				incorrectParts = incorrectParts,
				incorrectConnections = incorrectConnections,
			};
			SendDTI(JsonUtility.ToJson(new DTI()
			{
				dataType = DataType.PanelAssemblyEvaluationRevision,
				clientIPAddress = ipAddress,
				data = JsonUtility.ToJson(pa)
			}));
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
			ActivityManagerPanelAssembly.OnFinishPanelAssemblyActivity -= ActivityManagerPanelAssembly_OnFinishPanelAssemblyActivity;
		}
	}
}