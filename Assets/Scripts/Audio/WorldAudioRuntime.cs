using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace TamilNaduBusSimulator.Audio
{
    [DisallowMultipleComponent]
    public sealed class WorldAudioRuntime : MonoBehaviour
    {
        [SerializeField] private TamilNaduAudioCatalog catalog;
        [SerializeField] private AudioSource engineSource;
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioSource effectsSource;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

        private readonly Dictionary<TamilNaduSoundKind,
            AsyncOperationHandle<AudioClip>> loaded = 
            new Dictionary<TamilNaduSoundKind, AsyncOperationHandle<AudioClip>>();

        public float MasterVolume
        {
            get { return masterVolume; }
            set
            {
                masterVolume = Mathf.Clamp01(value);
                ApplyVolume();
            }
        }

        public void Play(TamilNaduSoundKind kind)
        {
            TamilNaduAudioRecord record = catalog == null ? null : catalog.Find(kind);
            if (record == null)
            {
                Debug.LogWarning("Audio is not configured for " + kind + ".", this);
                return;
            }

            AsyncOperationHandle<AudioClip> handle;
            if (!loaded.TryGetValue(kind, out handle))
            {
                handle = Addressables.LoadAssetAsync<AudioClip>(record.addressablesAddress);
                loaded[kind] = handle;
            }

            if (handle.IsDone)
                PlayLoaded(kind, record, handle.Result);
            else
                handle.Completed += operation => PlayLoaded(kind, record, operation.Result);
        }

        public void StopLoop(TamilNaduSoundKind kind)
        {
            if (kind == TamilNaduSoundKind.EngineIdle ||
                kind == TamilNaduSoundKind.EngineDrive)
            {
                if (engineSource != null)
                    engineSource.Stop();
            }
            else if (kind == TamilNaduSoundKind.Rain ||
                     kind == TamilNaduSoundKind.TrafficAmbience ||
                     kind == TamilNaduSoundKind.PassengerAmbience)
            {
                if (ambienceSource != null)
                    ambienceSource.Stop();
            }
        }

        private void PlayLoaded(
            TamilNaduSoundKind kind,
            TamilNaduAudioRecord record,
            AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogWarning("Addressable audio clip did not resolve for " + kind + ".", this);
                return;
            }

            bool loop = record.loop;
            AudioSource source =
                kind == TamilNaduSoundKind.EngineIdle ||
                kind == TamilNaduSoundKind.EngineDrive
                    ? engineSource
                    : kind == TamilNaduSoundKind.Rain ||
                      kind == TamilNaduSoundKind.TrafficAmbience ||
                      kind == TamilNaduSoundKind.PassengerAmbience
                        ? ambienceSource
                        : effectsSource;
            if (source == null)
                return;

            source.loop = loop;
            source.volume = record.volume * masterVolume;
            source.clip = clip;
            source.Play();
        }

        private void ApplyVolume()
        {
            if (engineSource != null) engineSource.volume *= masterVolume;
            if (ambienceSource != null) ambienceSource.volume *= masterVolume;
            if (effectsSource != null) effectsSource.volume *= masterVolume;
        }

        private void OnDestroy()
        {
            foreach (AsyncOperationHandle<AudioClip> handle in loaded.Values)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
            loaded.Clear();
        }
    }
}
