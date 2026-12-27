using System;
using System.Collections.Generic;

namespace Base
{
    [Serializable]
    public class VersionMapEntry
    {
        public string codeId;
        public string resourceVersion;
    }

    /// <summary>
    /// CDN version_map.json 的映射配置：代码迭代 ID -> 资源版本目录名。
    /// </summary>
    [Serializable]
    public class VersionMapConfig
    {
        public List<VersionMapEntry> mappings = new List<VersionMapEntry>();

        public bool TryGetResourceVersion(string codeId, out string resourceVersion)
        {
            if (mappings != null && !string.IsNullOrEmpty(codeId))
            {
                for (int i = 0; i < mappings.Count; i++)
                {
                    var entry = mappings[i];
                    if (entry != null && entry.codeId == codeId)
                    {
                        resourceVersion = entry.resourceVersion;
                        return !string.IsNullOrEmpty(resourceVersion);
                    }
                }
            }

            resourceVersion = null;
            return false;
        }
    }
}
