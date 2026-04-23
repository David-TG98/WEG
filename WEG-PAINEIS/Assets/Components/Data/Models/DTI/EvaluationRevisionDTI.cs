using System;
using System.Collections.Generic;

namespace Components.Data.Model
{
	[Serializable]
	public enum ValidationResult
	{
		Correct, Wrong, Missing
	}

	[Serializable]
	public class EvaluationRevisionConnectionItem
	{
		public string code;
		public ValidationResult result;
	}

	[Serializable]
	public class EvaluationRevisionConnections
	{
		public List<EvaluationRevisionConnectionItem> items;
	}

	[Serializable]
	public class EvaluationRevisionDTI
	{
		public string activityId;
		public List<EvaluationRevisionConnections> evaluationRevisions;
	}
}
