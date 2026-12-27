using System.Collections;
using Framework.Machine;
using UnityEngine;
using YooAsset;

namespace Base
{
    public class FsmCreatePackageDownloader : IState<AssetInitContext>
    {
        public void OnEnter(AssetInitContext context)
        {
            if (context.PlayMode == EPlayMode.EditorSimulateMode)
            {
                context.Machine.RequestChange(AssetInitState.UpdaterDone);
                return;
            }
            AssetManager.Instance.StartCoroutine(Download(context));
        }

        public void OnExit(AssetInitContext context)
        {
            context.Downloader = null;
        }

        private IEnumerator Download(AssetInitContext context)
        {
            var downloader = context.Package.CreateResourceDownloader(new ResourceDownloaderOptions(10, 3));
            context.Downloader = downloader;

            if (downloader.TotalDownloadCount == 0)
            {
                context.Machine.RequestChange(AssetInitState.UpdaterDone);
                yield break;
            }

            bool downloadCompleted = false;
            bool downloadSucceeded = true;
            string downloadError = null;
            downloader.DownloadError += args =>
            {
                downloadSucceeded = false;
                downloadError = args.ErrorInfo;
                context.SendState(EUpdateState.DownloadError, 0f, args.ErrorInfo);
            };
            downloader.DownloadCompleted += args =>
            {
                downloadCompleted = true;
                downloadSucceeded = args.Succeeded;
                if (!args.Succeeded) downloadError = args.Error;
            };

            downloader.StartDownload();
            context.SendState(EUpdateState.DownloadFiles, 0f, $"开始下载 {downloader.TotalDownloadCount} 个文件");

            while (!downloader.IsDone || !downloadCompleted)
            {
                float progress = downloader.TotalDownloadBytes > 0
                    ? (float)downloader.CurrentDownloadBytes / downloader.TotalDownloadBytes
                    : (downloader.TotalDownloadCount > 0
                        ? (float)downloader.CurrentDownloadCount / downloader.TotalDownloadCount
                        : 1f);
                context.SendState(EUpdateState.DownloadFiles, progress,
                    $"下载中 {downloader.CurrentDownloadCount}/{downloader.TotalDownloadCount}");
                yield return null;
            }

            if (!downloadCompleted || !downloadSucceeded)
            {
                context.Fail(string.IsNullOrEmpty(downloadError) ? "资源下载失败" : downloadError);
                yield break;
            }

            context.SendState(EUpdateState.DownloadFiles, 1f, "下载完成");
            context.Machine.RequestChange(AssetInitState.UpdaterDone);
        }
    }
}
