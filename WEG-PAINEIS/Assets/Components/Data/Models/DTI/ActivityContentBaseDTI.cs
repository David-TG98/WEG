using System;

namespace Components.Data.Model
{
	[Serializable]
	public enum EvaluationMode
	{
		PRACTICE,
		EXAM
	}

	[Serializable]
	public class ActivityContentBaseDTI
	{
		public string activityId;
		public string activityName;
		public int difficulty;
		public EvaluationMode evaluationMode;
	}
}