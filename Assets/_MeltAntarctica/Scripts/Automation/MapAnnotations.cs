using UnityEngine;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        void MapTag(Rect rect,string text,bool important){
            if(mapTagStyle==null)mapTagStyle=new GUIStyle(mapSmall){fontSize=13,wordWrap=false,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(7,7,2,2),normal={textColor=Color.white}};
            rect.width=Mathf.Min(245,mapTagStyle.CalcSize(new GUIContent(text)).x+4);rect.height=24;
            if(!mapLabels.Place(rect,new Rect(mapViewport.x+4,mapViewport.y+4,mapViewport.width-8,mapViewport.height-8),out var placed))return;
            Box(placed,new Color(.018f,.05f,.075f,.97f));GUI.Label(placed,text,mapTagStyle);
        }
        void MapLeader(Vector2 a,Vector2 b){var original=GUI.matrix;var delta=b-a;if(delta.sqrMagnitude<1)return;GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);Box(new Rect(a.x,a.y,delta.magnitude,1),new Color(.08f,.2f,.25f,.8f));GUI.matrix=original;}
        void DrawMapMarkers(Vector2 mouse){
            foreach(var group in mapMarkerLayout.groups){var p=group.screen;var m=group.machines[0];if(Vector2.Distance(group.anchor,p)>2)MapLeader(group.anchor,p);var rect=new Rect(p.x-13,p.y-13,26,26);Box(rect,new Color(.018f,.05f,.075f,.95f));
                if(group.machines.Count>1){var old=GUI.color;GUI.color=new Color(.55f,.86f,.94f);GUI.DrawTexture(rect,mapBorder);GUI.color=old;var labelStyle=mapSmall;GUI.Label(new Rect(p.x-10,p.y-11,24,23),group.machines.Count.ToString(),labelStyle);
                    if(Vector2.Distance(mouse,p)<18)MapTag(new Rect(p.x+18,p.y-12,200,24),group.machines.Count+" equipamentos · clique para ampliar",false);
                }else{
                    var tint=GUI.color;GUI.color=Category(m);GUI.DrawTexture(new Rect(p.x-9,p.y-9,18,18),mapIcons[(int)m.kind]);GUI.color=tint;
                    if(group.selected){GUI.color=Color.white;GUI.DrawTexture(new Rect(p.x-16,p.y-16,32,32),mapBorder);GUI.color=tint;}
                    bool hovered=Vector2.Distance(mouse,p)<18;if(group.selected||hovered||mapView.zoom>=4)MapTag(new Rect(p.x+19,p.y-12,130,24),"#"+m.id+(hovered?" "+session.snapshot.automation.rules.specs[(int)m.kind].title:""),group.selected);
                }
            }
        }
        void PickMapMarker(Vector2 mouse){
            MapMarkerGroup closest=null;float nearest=20;foreach(var group in mapMarkerLayout.groups){float distance=Vector2.Distance(group.screen,mouse);if(distance<nearest){nearest=distance;closest=group;}}
            if(closest==null)return;
            if(closest.machines.Count>1&&mapView.zoom<16){mapView.centre=new Vector2(closest.world.x,closest.world.z);mapView.targetZoom=Mathf.Min(18,mapView.targetZoom*1.8f);return;}
            foreach(var m in closest.machines)if(m.UsesArea){mapRobot=m.id;break;}
        }
    }
}
