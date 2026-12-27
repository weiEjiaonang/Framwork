using Framework.Machine;
using YooAsset;

namespace Base
{
    public class FsmUpdaterDone : IState<AssetInitContext>
    {
        public void OnEnter(AssetInitContext context)
        {
            if (!string.IsNullOrEmpty(context.Error))
            {
                context.Operation?.Finish(false, context.Error);
                return;
            }

            context.SendState(EUpdateState.Done, 1f, "更新完成");
            context.Operation?.Finish(true, null);
        }

        public void OnExit(AssetInitContext context)
        {
        }
    }
}
