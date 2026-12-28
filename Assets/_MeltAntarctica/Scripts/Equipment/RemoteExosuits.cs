using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaWorld
    {
        readonly Dictionary<int,ExosuitVisual> exoAvatars=new Dictionary<int,ExosuitVisual>();
        void SyncRemoteExosuit(Transform avatar,Worker w,ExpeditionState state){
            bool active=w.exosuit>0;avatar.GetComponent<Renderer>().enabled=!active;var helmet=avatar.Find("Polar helmet");if(helmet!=null)helmet.gameObject.SetActive(!active);
            if(exoAvatars.TryGetValue(w.id,out var suit)&&(suit==null||suit.Suit!=w.exosuit)){if(suit!=null){suit.gameObject.SetActive(false);Destroy(suit.gameObject);}exoAvatars.Remove(w.id);suit=null;}
            if(!active)return;if(suit==null){var root=new GameObject("Networked piloted exosuit");root.transform.SetParent(avatar,false);root.transform.localScale=new Vector3(1/.7f,1,1/.7f);suit=root.AddComponent<ExosuitVisual>();suit.Configure(w.exosuit,false);exoAvatars[w.id]=suit;}
            Vector3 origin=w.position+Vector3.up*.65f,dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;float range=ExosuitRules.Spec(w.exosuit).range;bool touching=IceLandscape.Trace(state,origin,dir,range,out var hit);var aim=touching?hit:origin+dir*range;
            suit.Animate(w,Mathf.Clamp01(Vector3.Distance(avatar.position,w.position)*4),aim,.6f);MeltContact(w.id,suit.Heating&&touching&&MeltSounds.Reaches(state,origin,aim),aim,ExosuitRules.Spec(w.exosuit).radius);
        }
    }
}
