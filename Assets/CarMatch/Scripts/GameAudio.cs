using System;
using UnityEngine;

namespace CarMatch
{
    [Serializable]
    public sealed class GameAudio
    {
        public AudioClip select, merge, win, lose;
        [Range(0,1)] public float volume = .55f;
        [NonSerialized] private AudioSource source;
        private const string Preference = "CarMatch.SoundEnabled";
        public bool Enabled { get; private set; } = true;
        public int SelectionCount { get; private set; }
        public int MergeCount { get; private set; }
        public int WinCount { get; private set; }
        public int LoseCount { get; private set; }

        public void Initialize(Transform parent)
        {
            if(source!=null) return;
            Enabled=PlayerPrefs.GetInt(Preference,1)!=0;
            var root=new GameObject("Game sound effects");
            root.transform.SetParent(parent,false);
            source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=false;
            source.spatialBlend=0;
            source.dopplerLevel=0;
            source.priority=64;
            source.ignoreListenerPause=false;
            if(select==null) select=Resources.Load<AudioClip>("Audio/Select");
            if(merge==null) merge=Resources.Load<AudioClip>("Audio/Merge");
            if(win==null) win=Resources.Load<AudioClip>("Audio/Win");
            if(lose==null) lose=Resources.Load<AudioClip>("Audio/Lose");
        }

        public void Toggle()
        {
            Enabled=!Enabled;
            PlayerPrefs.SetInt(Preference,Enabled?1:0);
            PlayerPrefs.Save();
            if(!Enabled && source!=null) source.Stop();
        }

        private void Play(AudioClip clip,float gain)
        {
            if(Enabled && source!=null && clip!=null) source.PlayOneShot(clip,volume*gain);
        }

        public void Selection() { SelectionCount++; Play(select,.58f); }
        public void Match() { MergeCount++; Play(merge,.85f); }
        public void Victory() { WinCount++; Play(win,1); }
        public void Defeat() { LoseCount++; Play(lose,.9f); }
        public void Stop() { if(source!=null) source.Stop(); }

        public void ClearCounters()
        {
            SelectionCount=MergeCount=WinCount=LoseCount=0;
        }
    }
}
