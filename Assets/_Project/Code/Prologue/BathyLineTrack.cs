using UnityEngine.Timeline;

namespace Deeploration.Prologue
{
    /// <summary>Battute di BATHY sulla Timeline: spostando una clip si spostano insieme voce e sottotitolo.</summary>
    [TrackColor(1f, 0.69f, 0.25f)]
    [TrackClipType(typeof(BathyLineClip))]
    [TrackBindingType(typeof(BathyScreen))]
    public sealed class BathyLineTrack : TrackAsset
    {
    }
}
