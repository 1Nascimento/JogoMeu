using UnityEngine;
namespace MeltAntarctica
{
    [CreateAssetMenu(menuName="Melt Antarctica/Equipment catalog")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "MeltAntarctica", "Assembly-CSharp", "EquipmentCatalog")]
    public class EquipmentCatalog : ScriptableObject
    {
        public ToolSpec[] tools=Defaults();
        public static ToolSpec[] Defaults()=>new[] {
            // Progression pass: one total heat budget per tool; prices include reach, footprint and duty cycle.
            new ToolSpec("Secador doméstico","Hair dryer",0,.8f,4.5f,.35f,3),
            new ToolSpec("Secador profissional","Pro dryer",400,2.4f,6,.6f,4.5f),
            new ToolSpec("Soprador térmico","Heat blower",1800,8,8.5f,1.1f,6.5f),
            new ToolSpec("Pistola térmica","Heat gun",6000,24,12,2,9),
            new ToolSpec("Lança-chamas Aurora","Aurora flame thrower",16000,60,16,3,12) };
    }
}
