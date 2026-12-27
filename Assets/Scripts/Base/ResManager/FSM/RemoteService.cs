using System.Collections.Generic;
using YooAsset;

namespace Base
{
    public class RemoteService : IRemoteService
    {
        private readonly string _defaultHostServer;
        private readonly string _fallbackHostServer;

        public RemoteService(string defaultHostServer, string fallbackHostServer = null)
        {
            _defaultHostServer = NormalizeHost(defaultHostServer);
            _fallbackHostServer = NormalizeHost(fallbackHostServer) ?? _defaultHostServer;
        }

        public static string NormalizeHost(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
                return null;
            host = host.Trim().TrimEnd('/');
            if (!host.StartsWith("http://", System.StringComparison.OrdinalIgnoreCase) &&
                !host.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase))
                host = "http://" + host;
            return host;
        }

        public IReadOnlyList<string> GetRemoteUrls(string fileName)
        {
            return new List<string>
            {
                $"{_defaultHostServer}/{fileName}",
                $"{_fallbackHostServer}/{fileName}",
            };
        }
    }
}
