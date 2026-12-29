using UnityEngine;
namespace MeltAntarctica
{
    [CreateAssetMenu(menuName="Melt Antarctica/Equipment catalog")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "MeltAntarctica", "Assembly-CSharp", "EquipmentCatalog")]
    public class EquipmentCatalog : ScriptableObject
    {
        public ToolSpec[] tools=Defaults();
        public static ToolSpec[] Defaults()=>new[] {
            // The first four tools are cheap and strong on purpose: a new one every 10 to 15 minutes, flame thrower
            // at 45 to 50 (robot playthroughs, casual player alone). From the EX-1 on nothing is discounted.
            // Progression pass: one total heat budget per tool; prices include reach, footprint and duty cycle.
            new ToolSpec("Secador doméstico","Hair dryer",0,1,4.5f,.35f,3),
            new ToolSpec("Secador profissional","Pro dryer",450,3.5f,6,.6f,4.5f),
            new ToolSpec("Soprador térmico","Heat blower",1500,10,8.5f,1.1f,6.5f),
            new ToolSpec("Pistola térmica","Heat gun",4000,25,12,2,9),
            new ToolSpec("Lança-chamas Aurora","Aurora flame thrower",11000,60,16,3,12) };
    }
}
