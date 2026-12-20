using UnityEngine;
namespace MeltAntarctica
{
    [CreateAssetMenu(menuName="Melt Antarctica/Equipment catalog")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "MeltAntarctica", "Assembly-CSharp", "EquipmentCatalog")]
    public class EquipmentCatalog : ScriptableObject
    {
        public ToolSpec[] tools=Defaults();
        public static ToolSpec[] Defaults()=>new[] {
            new ToolSpec("Secador doméstico","Hair dryer",0,1,5,.65f,3.5f),
            new ToolSpec("Secador profissional","Pro dryer",300,3,7,1,5),
            new ToolSpec("Soprador térmico","Heat blower",1200,8,9,1.5f,12),
            new ToolSpec("Pistola térmica","Heat gun",4000,20,12,2,16),
            new ToolSpec("Lança-chamas Aurora","Aurora flame thrower",12000,50,16,3,21) };
    }
}
