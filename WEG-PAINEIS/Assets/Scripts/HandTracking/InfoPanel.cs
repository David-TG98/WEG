using Components.Localization;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InfoPanel : MonoBehaviour
{
	public enum MessageType
	{
		aguardandoAtividade,
		atividadeFinalizada,
		conectado,
		insiraOCodigo,
		conectandoSupervisor,
		atividadeEmAndamento,
		obrigado,
		enviandoResposta,
		prontoParaProximaAtividade,
	}

	public static InfoPanel Instance;
	[SerializeField] private float minTimeBetweenAudios = 2;

	[SerializeField] private Message[] messages;

	private bool isItRunning;
	private List<MessageType> messagesToPlay;
	private MessageType previousTerm;

	[System.Serializable]
	private struct Message
	{
		public MessageType identifier;
		public GameObject text;
		public LocalizationAudioBehaviour audioBehaviour;
	}


	private readonly Dictionary<MessageType, Message> DicMessages = new Dictionary<MessageType, Message>();

	private void Awake()
	{
		Instance = this;

		messagesToPlay = new();
		DicMessages.Clear();
		foreach (var item in messages)
		{
			DicMessages.Add(item.identifier, item);
			DicMessages[item.identifier].text.SetActive(false);
		}
	}

	public void ReceiveMessage(MessageType messageType)
	{
		if (DicMessages != null && DicMessages[previousTerm].text != null)
			if (DicMessages[previousTerm].text != null)
				DicMessages[previousTerm].text.SetActive(false);
		previousTerm = messageType;
		if (DicMessages[messageType].text != null)
			DicMessages[messageType].text.SetActive(true);
		/*if (DicMessages[messageType].audioBehaviour == null)
            return;*/
		messagesToPlay.Add(messageType);
		if (!isItRunning)
			StartCoroutine(PlayAudioCoroutine());
	}

	private IEnumerator PlayAudioCoroutine()
	{
		isItRunning = true;
		while (messagesToPlay.Count > 0)
		{
			if (DicMessages[messagesToPlay[0]].audioBehaviour != null)
			{
				float audioClipLength = 0;
				try
				{
					audioClipLength = DicMessages[messagesToPlay[0]].audioBehaviour.AudioSource.clip.length;
					DicMessages[messagesToPlay[0]].audioBehaviour.Play();
				}
				catch
				{
					Debug.Log("Clip not found.");
				}
				messagesToPlay.RemoveAt(0);
				yield return new WaitForSeconds(audioClipLength + 1);
			}
			else
			{
				messagesToPlay.RemoveAt(0);
				yield return new WaitForEndOfFrame();
			}
		}
		isItRunning = false;
	}
}