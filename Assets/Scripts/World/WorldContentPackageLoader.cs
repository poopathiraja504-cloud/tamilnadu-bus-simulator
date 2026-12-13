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
    public sealed class WorldContentPackageLoader : MonoBehaviour
    {
        [SerializeField] private VisualAssetCatalog visualAssetCatalog;

        private readonly Dictionary<string, AsyncOperationHandle> packageHandles =
            new Dictionary<string, AsyncOperationHandle>(StringComparer.Ordinal);
        private bool isShuttingDown;

        public async Task DownloadDependenciesAsync(
            string packageAssetId,
            Action<float> reportProgress = null)
        {
            if (isShuttingDown)
                throw new ObjectDisposedException(nameof(WorldContentPackageLoader));
            if (visualAssetCatalog == null)
                throw new InvalidOperationException(
                    "Assign a VisualAssetCatalog before downloading world content.");

            VisualAssetRecord record = visualAssetCatalog.FindById(packageAssetId);
            if (record == null)
                throw new KeyNotFoundException(
                    "World package ID is not in the visual catalog: " + packageAssetId);
            if (record.kind != VisualAssetKind.DistrictEnvironment &&
                record.kind != VisualAssetKind.RouteEnvironment)
                throw new InvalidOperationException(
                    "Only district or route environment records can be downloaded as map packages.");
            if (record.readiness != VisualAssetReadiness.ReadyForIntegration)
                throw new InvalidOperationException(
                    "World package '" + record.id +
                    "' is not ready. Attach and license its Addressable source asset first.");
            if (string.IsNullOrWhiteSpace(record.address))
                throw new InvalidOperationException(
                    "World package '" + record.id + "' has no Addressables address.");

            AsyncOperationHandle existing;
            if (packageHandles.TryGetValue(record.id, out existing))
            {
                await AwaitPackage(existing, reportProgress);
                return;
            }

            AsyncOperationHandle operation =
                Addressables.DownloadDependenciesAsync(record.address, false);
            packageHandles.Add(record.id, operation);
            try
            {
                await AwaitPackage(operation, reportProgress);
                if (isShuttingDown)
                    throw new ObjectDisposedException(nameof(WorldContentPackageLoader));
            }
            catch
            {
                packageHandles.Remove(record.id);
                if (operation.IsValid())
                    Addressables.Release(operation);
                throw;
            }
        }

        public bool ReleasePackage(string packageAssetId)
        {
            if (string.IsNullOrWhiteSpace(packageAssetId))
                throw new ArgumentException(
                    "A package asset ID is required.", nameof(packageAssetId));

            AsyncOperationHandle operation;
            if (!packageHandles.TryGetValue(packageAssetId, out operation))
                return false;

            packageHandles.Remove(packageAssetId);
            if (operation.IsValid())
                Addressables.Release(operation);
            return true;
        }

        private static async Task AwaitPackage(
            AsyncOperationHandle operation,
            Action<float> reportProgress)
        {
            while (!operation.IsDone)
            {
                if (reportProgress != null)
                    reportProgress(Mathf.Clamp01(operation.PercentComplete));
                await Task.Yield();
            }

            if (operation.Status != AsyncOperationStatus.Succeeded)
                throw new InvalidOperationException(
                    "Addressables failed to download package dependencies.",
                    operation.OperationException);
            if (reportProgress != null)
                reportProgress(1f);
        }

        private void OnDestroy()
        {
            isShuttingDown = true;
            var handles = new List<AsyncOperationHandle>(packageHandles.Values);
            packageHandles.Clear();
            foreach (AsyncOperationHandle handle in handles)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }
    }
}
