using Components.Data.Model;
using ScriptableObjectArchitecture;
using System;
using UnityEngine;

public class ActivityManagerBase : MonoBehaviour
{
	[SerializeField] protected TimerController timerController;
	[SerializeField] protected BoolGameEvent activityModelsVisibility;
	[SerializeField] protected BoolGameEvent nextActivityModelVisibility;
	[SerializeField] protected BoolGameEvent finishActivityModelVisibility;

	protected bool isRunningExercise;
	protected string activityId;
	public event Action<string, int, int, float> OnFinishActivity = delegate { };

	public bool IsShowingTip { get; private set; }
	public bool IsPractice { get => currentActivity.evaluationMode == EvaluationMode.PRACTICE; }
	public bool IsRunningExercise { get => isRunningExercise; }

	protected virtual void Start()
	{
		//activityModelsVisibility?.Raise(false);
		nextActivityModelVisibility?.Raise(false);
		finishActivityModelVisibility?.Raise(false);
	}

	protected ActivityContentBaseDTI currentActivity;

	public virtual void ReceiveActivity(ActivityContentBaseDTI activityContentDTI)
	{
		activityId = activityContentDTI.activityId;
		IsShowingTip = false;
		isRunningExercise = true;
		currentActivity = activityContentDTI;
		timerController?.StartTimer();
		activityModelsVisibility?.Raise(true);
	}

	public void Dica()
	{
		if (currentActivity.evaluationMode == EvaluationMode.EXAM)
			return;
		IsShowingTip = !IsShowingTip;
	}

	[Button("Try Finish")]
	public virtual void TryFinish()
	{
		if (isRunningExercise == false)
		{
			Debug.Log("Atividade não está sendo executada");
			return;
		}

		timerController?.StopTimer();
		//activityModelsVisibility?.Raise(false);
		OnFinishActivity?.Invoke(activityId, 10, 0, timerController != null ? timerController.GetCurrentTime : 0);
	}

	//public void CallOnFinishActivity()
	//{
	//    OnFinishActivity?.Invoke(activityId, 10, 0, timerController.GetCurrentTime);
	//}

	public virtual void PauseActivity(bool toPause)
	{
		if (toPause)
			StopAllCoroutines();

		isRunningExercise = toPause;
		activityModelsVisibility?.Raise(toPause);
	}

	//private void FinishActivity()
	//{
	//    StopAllCoroutines();
	//    isRunningExercise = false;
	//}
}