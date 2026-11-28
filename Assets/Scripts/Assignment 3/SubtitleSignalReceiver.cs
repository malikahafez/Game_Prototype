using UnityEngine;
using UnityEngine.Playables;

public class SubtitleSignalReceiver : MonoBehaviour, INotificationReceiver
{
    public TransitionCutsceneController cutsceneController;

    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (notification is SubtitleSignalEmitter subEmitter && cutsceneController != null)
        {
            cutsceneController.SetSubtitle(subEmitter.subtitleLine);
        }
    }
}