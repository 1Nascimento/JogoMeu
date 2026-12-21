using UnityEngine;
namespace MeltAntarctica
{
    [CreateAssetMenu(menuName="Melt Antarctica/Equipment catalog")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "MeltAntarctica", "Assembly-CSharp", "EquipmentCatalog")]
    public class EquipmentCatalog : ScriptableObject
    {
        public ToolSpec[] tools=Defaults();
        public static ToolSpec[] Defaults()=>new[] {
            // Dec 2026 balance from voxel-world melt tests: the starting dryers are weaker and leave a smaller spot.
            new ToolSpec("Secador doméstico","Hair dryer",0,.6f,4.5f,.3f,3),
            new ToolSpec("Secador profissional","Pro dryer",250,1.8f,6,.55f,4.5f),
            new ToolSpec("Soprador térmico","Heat blower",1500,6,8.5f,1.1f,11),
            new ToolSpec("Pistola térmica","Heat gun",5000,20,12,2,16),
            new ToolSpec("Lança-chamas Aurora","Aurora flame thrower",14000,50,16,3,21) };
    }
}
