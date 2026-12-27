using System.Collections;
using Framework.Machine;
using UnityEngine;
using YooAsset;

namespace Base
{
    public class FsmRequestPackageVersion : IState<AssetInitContext>
    {
        public void OnEnter(AssetInitContext context)
        {
            AssetManager.Instance.StartCoroutine(RequestVersion(context));
        }

        public void OnExit(AssetInitContext context)
        {
        }

        private IEnumerator RequestVersion(AssetInitContext context)
        {
            context.SendState(EUpdateState.FatchVersion, 0f, "获取资源版本");

            var op = context.Package.RequestPackageVersionAsync();
            yield return op;
            if (op.Status != EOperationStatus.Succeeded)
            {
                context.Fail(op.Error);
                yield break;
            }

            context.PackageVersion = op.PackageVersion;
            context.Machine.RequestChange(AssetInitState.UpdatePackageManifest);
        }
    }
}
