using UnityEngine;
namespace MeltAntarctica
{
    [CreateAssetMenu(menuName="Melt Antarctica/Station audio settings")]
    public sealed class StationAudioSettings:ScriptableObject
    {
        [Range(0,1)]public float footstepsVolume=.55f;
        [Range(0,1)]public float interiorFootstepsMultiplier=.6f;
        [Range(0,1)]public float doorVolume=.18f;
        [Range(0,1)]public float clickVolume=.12f;
        [Range(0,1)]public float confirmationVolume=.2f;
        public static StationAudioSettings Load()=>Resources.Load<StationAudioSettings>("CommandArt/StationAudio");
    }
    public sealed class FootstepMaterial:MonoBehaviour {public FootSurface surface=FootSurface.Metal;}
}
