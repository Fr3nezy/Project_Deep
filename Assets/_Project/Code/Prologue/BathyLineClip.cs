using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Deeploration.Prologue
{
    public sealed class BathyLineClip : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private SubtitleLine line;
        [Tooltip("Espressione di BATHY per questa battuta; resta finché non parte la successiva.")]
        [SerializeField] private BathyMood mood = BathyMood.Neutral;

        public SubtitleLine Line { get => line; set => line = value; }
        public ClipCaps clipCaps => ClipCaps.None;
        public override double duration => line != null && line.voice != null ? line.voice.length : base.duration;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<BathyLineBehaviour>.Create(graph);
            playable.GetBehaviour().Line = line;
            playable.GetBehaviour().Mood = mood;
            return playable;
        }
    }

    public sealed class BathyLineBehaviour : PlayableBehaviour
    {
        public SubtitleLine Line;
        public BathyMood Mood;
        private BathyScreen screen;

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            // In Editor la Timeline si può scorrere a gioco fermo: lì niente voce né testo.
            if (!Application.isPlaying || Line == null) return;
            screen = playerData as BathyScreen;
            if (screen != null) screen.Say(Line, Mood, (float)playable.GetTime());
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            if (screen != null) screen.EndLine(Line);
        }
    }
}
