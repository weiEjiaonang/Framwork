
using System.IO;
namespace YooAsset.Editor
{
    [DisplayName("定位地址: 相对收集路径")]
    public class AddressByRelativeGameRes : IAddressRule
    {
        string IAddressRule.GetAssetAddress(AddressRuleData data)
        {
            return data.AssetPath.Replace("Assets/RawResources/", "");
        }
    }
}
