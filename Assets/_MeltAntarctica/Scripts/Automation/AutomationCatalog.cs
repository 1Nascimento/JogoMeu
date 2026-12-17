using UnityEngine;
namespace MeltAntarctica
{
    [CreateAssetMenu(menuName="Melt Antarctica/Automation catalog")]
    public sealed class AutomationCatalog:ScriptableObject
    {
        public AutomationRules rules=new AutomationRules();
        public static AutomationRules Load(){var asset=Resources.Load<AutomationCatalog>("Automation/Catalog");var value=asset==null?new AutomationRules():JsonUtility.FromJson<AutomationRules>(JsonUtility.ToJson(asset.rules));value.Validate();return value;}
    }
}
