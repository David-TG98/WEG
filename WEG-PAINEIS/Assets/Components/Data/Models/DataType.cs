using System;

namespace Components.Data.Model
{
	[Serializable]
	public enum DataType
	{
		ActivityContent,
		ActivityScore,
		Login,
		StreamRequest,
		CameraChangeRequest,
		EvaluationStatus,
		ReceivedResponse,
		EvaluationFinished,
		StatorEvaluationRevision,
		PaintingContent,
		PaintingEvaluationRevision,
		MotorContent,
		MotorEvaluationRevision,
		GeneralStatus,
		TerminalPlateContent,
		TerminalPlanteEvaluationRevision,
		PanelAssemblyContent,
		PanelAssemblyEvaluationRevision,
		Reconnect,
	}
}
