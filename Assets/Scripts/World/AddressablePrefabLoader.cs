using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TamilNaduBusSimulator.WorldData;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace TamilNaduBusSimulator.World
{
    [DisallowMultipleComponent]
    public sealed class AddressablePrefabLoader : MonoBehaviour
    {
        [SerializeField] private VisualAssetCatalog visualAssetCatalog;

        private readonly HashSet<GameObject> ownedInstances = new HashSet<GameObject>();
        private bool isShuttingDown;

        public VisualAssetCatalog Catalog { get { return visualAssetCatalog; } }

        public async Task<GameObject> InstantiateAsync(
            string assetId,
            Transform parent = null)
        {
            if (isShuttingDown)
                throw new ObjectDisposedException(nameof(AddressablePrefabLoader));
            if (visualAssetCatalog == null)
                throw new InvalidOperationException(
                    "Assign a VisualAssetCatalog before loading world assets.");

            VisualAssetRecord record = visualAssetCatalog.FindById(assetId);
            if (record == null)
                throw new KeyNotFoundException(
                    "Visual asset ID is not in the catalog: " + assetId);
            if (record.readiness != VisualAssetReadiness.ReadyForIntegration)
                throw new InvalidOperationException(
                    "Visual asset '" + record.id +
                    "' is not approved for integration. Attach an appropriately licensed " +
                    "source asset and complete the catalog validation first.");
            if (string.IsNullOrWhiteSpace(record.address))
                throw new InvalidOperationException(
                    "Visual asset '" + record.id + "' has no Addressables address.");

            AsyncOperationHandle<GameObject> handle =
                Addressables.InstantiateAsync(record.address, parent, false);
            try
            {
                GameObject instance = await handle.Task;
                if (handle.Status != AsyncOperationStatus.Succeeded || instance == null)
                    throw new InvalidOperationException(
                        "Addressables failed to instantiate '" + record.address + "'.",
                        handle.OperationException);
                if (isShuttingDown)
                {
                    Addressables.ReleaseInstance(instance);
                    throw new ObjectDisposedException(nameof(AddressablePrefabLoader));
                }

                ownedInstances.Add(instance);
                return instance;
            }
            catch
            {
                if (handle.IsValid() && handle.Status != AsyncOperationStatus.Succeeded)
                    Addressables.Release(handle);
                throw;
            }
        }

        public bool Release(GameObject instance)
        {
            if (instance == null || !ownedInstances.Remove(instance))
                return false;

            if (!Addressables.ReleaseInstance(instance))
                throw new InvalidOperationException(
                    "Addressables could not release a world instance owned by this loader.");
            return true;
        }

        private void OnDestroy()
        {
            isShuttingDown = true;
            var instances = new List<GameObject>(ownedInstances);
            ownedInstances.Clear();
            foreach (GameObject instance in instances)
            {
                if (instance != null && !Addressables.ReleaseInstance(instance))
                    Debug.LogError(
                        "Addressables failed to release an owned visual-world instance.", this);
            }
        }
    }
}
