using UnityEngine;
using UnityEngine.Timeline;

public class SubtitleSignalEmitter : SignalEmitter
{
    [TextArea(2, 4)]
    public string subtitleLine;
}