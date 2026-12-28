using Base;
using cfg;
using Luban;

namespace Config
{
    /// <summary>
    /// 配置表入口（独立热更程序集 Config）。
    /// 运行时数据来自 YooAsset 的 Config 目录（Assets/RawResources/Config，bin 格式），
    /// 首次访问时同步加载并解析全部表，之后复用同一份 Tables。
    /// </summary>
    public static class ConfigManager
    {
        private const string ConfigRoot = "Config/";
        private static Tables _tables;

        public static Tables Tables => _tables ??= Load();

        /// <summary>
        /// 丢弃已加载的配置，下次访问 Tables 时重新从 YooAsset 读取（热更后重载用）。
        /// </summary>
        public static void Reload()
        {
            _tables = null;
        }

        private static Tables Load()
        {
            var packageName = AssetManager.Instance != null ? AssetManager.Instance.packageName : "main";
            return new Tables(file => new ByteBuf(AssetLoadFacade.LoadBytesSync(ConfigRoot + file + ".bytes", packageName)));
        }
    }
}
