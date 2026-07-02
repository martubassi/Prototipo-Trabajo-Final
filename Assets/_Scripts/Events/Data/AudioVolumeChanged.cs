namespace TowerDefense.Events
{
    public enum AudioChannel { Master, Music, SFX }

    public struct AudioVolumeChangedEvent
    {
        public AudioChannel Channel;
        public float Volume;
    }
}
