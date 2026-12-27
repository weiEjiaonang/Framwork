using System.Collections;
using Framework.Machine;
using UnityEngine;
using YooAsset;

namespace Base
{
    public class FsmUpdatePackageManifest : IState<AssetInitContext>
    {
        public void OnEnter(AssetInitContext context)
        {
            AssetManager.Instance.StartCoroutine(UpdateManifest(context));
        }

        public void OnExit(AssetInitContext context)
        {
        }

        private IEnumerator UpdateManifest(AssetInitContext context)
        {
            context.SendState(EUpdateState.UpdateManifest, 0f, "更新资源清单");

            var op = context.Package.LoadPackageManifestAsync(new LoadPackageManifestOptions(context.PackageVersion, 60));
            yield return op;
            if (op.Status != EOperationStatus.Succeeded)
            {
                context.Fail(op.Error);
                yield break;
            }

            context.Machine.RequestChange(AssetInitState.CreatePackageDownloader);
        }
    }
}
