using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        int shopPage,placementId,areaMachineId,autoSelected,selectedPlant,previewConnection,previewBend;float previewYaw,markRadius=4,nextManual;
        GameObject placementGhost;Material ghostMaterial;LineRenderer markRing;AutomationEngine previewEngine;Vector2 autoScroll,shopScroll;Vector3 previewPosition;bool previewValid;string placementReason="";
        bool automationDiagnostic;float nextCannonAim;
        MachineState OperatedCannon(){var data=session?.snapshot?.automation;if(data==null)return null;foreach(var m in data.machines)if((m.IsCar||m.IsSaucer)&&!m.packed&&m.operatorSlot==session.localId+1)return m;return null;}
        // Manual cannon control: the barrel converges on the point under the crosshair. Returns true while operating,
        // so the hand tool stays idle.
        bool CannonInput(bool fire)=>ThermalVehicleInput(fire);
        bool AutomationBusy=>placementId!=0||areaMachineId!=0;
        void ConfigureAutomation(){var previewGame=session.IsHost?session.authority:new Expedition();if(!session.IsHost)previewGame.state=session.snapshot;previewEngine=previewGame.Automation;world.automation.Bind(previewEngine);}
        void CancelAutomationPlacement(){placementId=areaMachineId=0;if(placementGhost!=null)Destroy(placementGhost);if(ghostMaterial!=null)Destroy(ghostMaterial);if(markRing!=null){Destroy(markRing.sharedMaterial);Destroy(markRing.gameObject);}placementGhost=null;ghostMaterial=null;markRing=null;}
        void BeginPlacement(MachineState m){CancelAutomationPlacement();placementId=m.id;previewBend=m.bend;previewYaw=Mathf.Repeat(Mathf.Round(yaw/90)*90,360);panel="";Lock(true);BuildGhost(m);}
        void BuildGhost(MachineState m){if(placementGhost!=null)Destroy(placementGhost);placementGhost=AutomationModels.Build(m.kind,previewBend);placementGhost.name="Placement preview · no collision";placementGhost.transform.SetParent(world.transform,false);
            if(ghostMaterial==null){ghostMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));ghostMaterial.SetFloat("_Surface",1);ghostMaterial.SetFloat("_SrcBlend",5);ghostMaterial.SetFloat("_DstBlend",10);ghostMaterial.SetFloat("_ZWrite",0);ghostMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");ghostMaterial.renderQueue=3000;}
            foreach(var r in placementGhost.GetComponentsInChildren<MeshRenderer>())if(r.enabled)r.sharedMaterial=ghostMaterial;
        }
        bool AimGround(float range,out Vector3 point){point=Vector3.zero;if(view==null)return false;float nearest=range+1;foreach(var hit in Physics.RaycastAll(view.transform.position,view.transform.forward,range,~0,QueryTriggerInteraction.Ignore)){if(hit.collider.GetComponentInParent<AutomationActor>()!=null||hit.collider.GetComponentInParent<CharacterController>()!=null)continue;if(hit.distance<nearest){nearest=hit.distance;point=hit.point;}}return nearest<=range;}
        AutomationActor AimedMachine(){if(view==null)return null;if(Physics.Raycast(view.transform.position,view.transform.forward,out var hit,4,~0,QueryTriggerInteraction.Ignore))return hit.collider.GetComponentInParent<AutomationActor>();return null;}
        void OpenAutomationAtAim(){var hit=AimedMachine();if(hit==null)return;autoSelected=hit.id;var machine=session.snapshot.automation?.Find(hit.id);selectedPlant=machine?.plant??0;panel="automation";Lock(false);PlayClick();}
        void AutomationInput()
        {
            var keyboard=Keyboard.current;var mouse=Mouse.current;if(panel=="capture"||keyboard==null||mouse==null||session?.snapshot==null||view==null)return;
            bool controls=!automationDiagnostic;if(controls&&keyboard.mKey.wasPressedThisFrame&&(panel==""||panel=="automation")){OpenAutomationMap(autoSelected,false);return;}if(panel=="automationmap")return;
            if(controls&&keyboard.bKey.wasPressedThisFrame&&!AutomationBusy){panel=panel=="automation"?"":"automation";Lock(panel=="");}
            if(controls&&Me?.exosuit==0&&panel==""&&!AutomationBusy&&keyboard.fKey.isPressed&&Time.unscaledTime>=nextManual){nextManual=Time.unscaledTime+.2f;session.Send(new Command{kind="auto/collect"});}
            if(!AutomationBusy||panel!="")return;var data=session.snapshot.automation;if(data==null)return;
            if(placementId!=0){var m=data.Find(placementId);if(m==null||!m.packed){CancelAutomationPlacement();return;}
                if(controls&&keyboard.qKey.wasPressedThisFrame)previewYaw=Mathf.Repeat(previewYaw+90,360);
                if(controls&&m.kind==MachineKind.Belt&&mouse.scroll.ReadValue().y!=0){previewBend=previewBend==0?1:previewBend==1?-1:0;BuildGhost(m);}
                previewValid=AimGround(18,out previewPosition);previewConnection=0;
                if(previewValid&&m.kind==MachineKind.Belt){float distance=3.5f;foreach(var target in data.machines)if(!target.packed&&target.id!=m.id&&(target.AcceptsIce||target.kind==MachineKind.Belt)){float d=AutomationEngine.FlatDistance(previewPosition,AutomationPorts.Inlet(target));if(d<distance){distance=d;previewConnection=target.id;}}
                    if(previewConnection!=0)previewPosition=AutomationPorts.Inlet(data.Find(previewConnection))-Quaternion.Euler(0,previewYaw,0)*AutomationPorts.BeltLocal(1,previewBend);
                }
                if(previewValid)previewValid=previewEngine.CanPlace(m,previewPosition,previewYaw,previewBend,previewConnection,out placementReason);else placementReason="Mire num terreno a até 18 metros";if(previewValid&&m.kind!=MachineKind.Belt)placementReason=previewEngine.LinkHint(m,previewPosition);
                placementGhost.SetActive(true);placementGhost.transform.SetPositionAndRotation(previewPosition,Quaternion.Euler(0,previewYaw,0));ghostMaterial.color=previewValid?new Color(.12f,.85f,.58f,.3f):new Color(1,.22f,.08f,.3f);
                if(controls&&mouse.leftButton.wasPressedThisFrame){if(previewValid){session.Send(new Command{kind="auto/place",value=m.id,position=previewPosition,yaw=previewYaw,mode=previewBend,target=previewConnection});if(!m.packed)CancelAutomationPlacement();}else Notify(placementReason);}
            }else{
                previewValid=AimGround(30,out previewPosition)&&previewPosition.x>-95&&previewPosition.x<95&&previewPosition.z>IceLandscape.Front+1&&previewPosition.z<IceLandscape.Back-1;var machine=data.Find(areaMachineId);if(machine==null){CancelAutomationPlacement();return;}float maxRadius=AutomationRules.MaxAreaRadius(machine.kind);markRadius=Mathf.Clamp(markRadius+(controls?Mathf.Sign(mouse.scroll.ReadValue().y)*.5f:0),1,maxRadius);
                if(markRing==null){var go=new GameObject("Task area preview");go.transform.SetParent(world.transform,false);markRing=go.AddComponent<LineRenderer>();markRing.positionCount=64;markRing.loop=true;markRing.widthMultiplier=.045f;markRing.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));markRing.sharedMaterial.color=machine.IsBreaker?new Color(1,.55f,.12f):new Color(.12f,.8f,.94f);}
                markRing.gameObject.SetActive(previewValid);for(int i=0;i<64;i++){float angle=i*Mathf.PI/32;Vector3 p=previewPosition+new Vector3(Mathf.Cos(angle)*markRadius,0,Mathf.Sin(angle)*markRadius);if(world.automation.Ground(p,out var floor,out _))p.y=floor.y;markRing.SetPosition(i,p+Vector3.up*.06f);}
                placementReason=(machine.IsBreaker?"EXTRAÇÃO · só gelo vai para a usina":"LIMPEZA · calor e relatório normal")+" · raio "+markRadius.ToString("F1")+" / "+maxRadius.ToString("F0")+" m";
                if(controls&&previewValid&&mouse.leftButton.wasPressedThisFrame){session.Send(new Command{kind="auto/area",value=areaMachineId,position=previewPosition,radius=markRadius});CancelAutomationPlacement();Notify("Área enviada à autoridade da partida");}
            }
        }
        void DrawAutomationOverlay()
        {
            if(Me==null||panel!="")return;
            if(AutomationBusy){Box(new Rect(405,595,835,105),new Color(.025f,.065f,.1f,.96f));Label(425,607,795,placementReason);Label(425,655,795,placementId!=0?"Clique: confirmar · Q: girar · roda do mouse: curva da esteira · Esc: cancelar":"Clique: marcar área · roda do mouse: ajustar raio · Esc: cancelar",small);}
            else if(OperatedCannon() is MachineState gun){Box(new Rect(405,600,835,90),new Color(.12f,.05f,.1f,.94f));Label(425,610,795,"CARRO TÉRMICO #"+gun.id+" · "+gun.message);Label(425,650,795,"WASD dirigir · Espaço/H frear · R recarga · G sair · "+gun.consumedKW.ToString("F0")+" kW",small);}
            else {var actor=AimedMachine();if(actor!=null){var m=session.snapshot.automation?.Find(actor.id);if(m!=null){Box(new Rect(430,560,610,60),new Color(.025f,.065f,.1f,.92f));Label(445,572,580,(m.IsCar||m.IsSaucer?"[G] pilotar  [E] ":"[E] ")+m.message+"  ·  #"+m.id,small);}}
                int starved=0;var all=session.snapshot.automation;if(all!=null)foreach(var n in all.machines)if(!n.packed&&n.on&&(n.mode==MachineMode.NoEnergy||(n.message??"").StartsWith("Energia reservada")||(n.message??"").StartsWith("Sem energia")||(n.message??"").StartsWith("Aguardando energia")))starved++;
                if(starved>0){Box(new Rect(420,640,560,40),new Color(.35f,.12f,.04f,.92f));Label(435,648,540,"ENERGIA INSUFICIENTE · "+starved+" máquina(s) aguardando · B para prioridades",small);}
                Label(420,688,820,Me.exosuit>0?"B · gestão glacial   |   EXO · fogo térmico nas duas palmas":"B · gestão glacial   |   F · coletar gelo à mão   |   gelo transportado: "+Me.iceCargo.ToString("F2")+" m³",small);
            }
        }
        int Cycle(int selected,List<MachineState> choices){if(choices.Count==0)return 0;int index=choices.FindIndex(m=>m.id==selected);return choices[(index+1)%choices.Count].id;}
        // The one upgrade of a power plant, breaker or water plant. Says what it does and why it cannot be bought now.
        void UpgradeButton(MachineState m,float y,Worker worker,bool owner)
        {
            var rules=session.snapshot.automation.rules;string gain=m.IsPlant?"mais energia e vagas":m.IsWaterPlant?"o dobro de gelo por minuto":"mais rápido e carga maior";
            if(!AutomationEngine.CanUpgrade(m)){if(m.IsPlant||m.IsBreaker||m.IsWaterPlant)Label(705,y+8,450,"Melhoria instalada: "+gain,small);return;}
            int price=AutomationEngine.UpgradePrice(rules,m);bool was=GUI.enabled;GUI.enabled=owner&&(session.snapshot.infiniteMoney||worker.money>=price);
            if(Button(705,y,450,"Melhorar · $ "+price.ToString("N0")+" · "+gain)){
                var probe=new MachineState{id=m.id,kind=AutomationEngine.UpgradeOf(m.kind),position=m.position,yaw=m.yaw};
                if(!m.packed&&Vector3.Distance(worker.position,m.position+Vector3.up*.6f)>=(m.IsPlant?rules.specs[(int)m.kind].radius+1.6f:4))Notify("Chegue perto da máquina para instalar a melhoria");
                else if(!m.packed&&m.IsPlant&&!previewEngine.CanPlace(probe,probe.position,probe.yaw,0,0,out _))Notify("A usina melhorada é maior: recolha e coloque num lugar com mais espaço");
                else session.Send(new Command{kind="auto/upgrade",value=m.id});
            }
            GUI.enabled=was;
        }
        string MachineDescription(MachineKind kind){
            switch(kind){
                case MachineKind.Plant:return Text("1º passo. Transforma gelo em energia e alimenta sozinha tudo a até 40 m.","Step 1. Turns ice into energy and powers everything within 40 m by itself.");
                case MachineKind.AdvancedPlant:return MachineDescription(MachineKind.Plant);
                case MachineKind.Breaker:return Text("2º passo. Procura gelo sozinho, leva às usinas e volta para recarregar.","Step 2. Finds ice by itself, carries it to the plants and returns to recharge.");
                case MachineKind.AdvancedBreaker:return MachineDescription(MachineKind.Breaker);
                case MachineKind.Belt:return Text("Opcional. Leva gelo de mais longe até uma usina.","Optional. Carries ice to a plant from farther away.");
                case MachineKind.WaterMelter:return Text("3º passo. Transforma gelo em água. Uma por jogador.","Step 3. Turns ice into water. One per player.");
                case MachineKind.Purifier:return Text("Opcional. A água purificada vale o dobro por litro.","Optional. Purified water is worth double per litre.");
                case MachineKind.Seller:return Text("4º passo. Vende a água sozinho, sem precisar autorizar.","Step 4. Sells the water by itself, nothing to authorize.");
                case MachineKind.ThermalDrone:return Text("Derrete neve e gelo automaticamente na área marcada. Recarrega na estação de drones.","Automatically melts snow and ice in its marked area. Recharges at a drone station.");
                case MachineKind.AdvancedThermalDrone:return Text("Drone de maior alcance e potência para limpar áreas maiores. Usa estação de drones.","More powerful drone with greater reach for larger areas. Uses a drone station.");
                case MachineKind.DroneStation:return Text("Conecta-se à usina e recarrega os drones térmicos automaticamente.","Connects to a plant and automatically recharges thermal drones.");
                case MachineKind.AdvancedThermalCannon:return Text("Carro que você dirige, com um canhão térmico. Com o piloto automático, também trabalha sozinho.","A car you drive, with a thermal cannon. With the autopilot, it also works by itself.");
                case MachineKind.AutomaticThermalVehicle:return Text("Melhoria do carro: ele derrete sozinho a área do mapa e volta à estação de recarga.","Car upgrade: it melts its map area by itself and returns to the charging dock.");
                case MachineKind.VehicleDock:return Text("Usa energia da usina para recarregar veículos térmicos e o disco voador.","Uses plant power to recharge thermal vehicles and the flying saucer.");
                case MachineKind.ThermalSaucer:return Text("Aeronave pilotável com feixe térmico de alta potência para derreter grandes volumes.","Pilotable aircraft with a high-power thermal beam for melting large volumes.");
                default:return "";
            }
        }
        void DrawAutomationPanel()
        {
            var data=session?.snapshot?.automation;if(data==null||Me==null)return;var worker=Me;
            if(panel=="autoshop"){
                Label(420,115,650,CentralLayout.Title(CentralStation.Shop,settings.english),heading);EquipmentTabs();bool here=CentralLayout.CanUse(worker.position,CentralStation.Shop);
                string[] categories=settings.english?new[]{"Water line","Automatic melting"}:new[]{"Linha de água","Degelo automático"};
                int[][] kinds={new[]{0,2,9,12,11,4},new[]{16,17,18,20,(int)MachineKind.AutomaticThermalVehicle,21,(int)MachineKind.ThermalSaucer}};
                for(int c=0;c<categories.Length;c++){
                    if(Button(420,222+c*46,210,categories[c])&&shopPage!=c){shopPage=c;shopScroll=Vector2.zero;}
                    if(shopPage==c)Box(new Rect(414,222+c*46,4,39),new Color(1,.4f,.15f));
                }
                if(Button(420,535,210,Text("Minhas máquinas","My machines")))panel="automation";
                // Leave room for wrapped titles and descriptions; longer categories can scroll.
                const float rowHeight=90;
                shopScroll=GUI.BeginScrollView(new Rect(646,220,540,410),shopScroll,new Rect(0,0,520,Mathf.Max(410,kinds[shopPage].Length*rowHeight)));
                for(int j=0;j<kinds[shopPage].Length;j++){
                    int i=kinds[shopPage][j];float y=j*rowHeight;var spec=data.rules.specs[i];bool ownsWater=i==(int)MachineKind.WaterMelter&&!session.snapshot.infiniteMoney&&data.machines.Exists(m=>m.IsWaterPlant&&m.owner==worker.id);
                    Box(new Rect(0,y,516,rowHeight-5),new Color(.055f,.105f,.14f,.95f));
                    var icon=Resources.Load<Texture2D>("Automation/Icon"+i);if(icon==null||i>=19){MapArt();icon=mapIcons[i];}if(icon!=null)GUI.DrawTexture(new Rect(6,y+14,52,52),icon);
                    float force=ToolRules.Force(spec,(MachineKind)i),strongest=0;foreach(int k in kinds[shopPage])strongest=Mathf.Max(strongest,ToolRules.Force(data.rules.specs[k],(MachineKind)k));
                    if(force>0)ForceBar(384,y+64,force,strongest,56,74);
                    GUI.Label(new Rect(67,y+3,310,34),spec.title,bodyStyle);
                    GUI.Label(new Rect(67,y+36,310,47),i==(int)MachineKind.AutomaticThermalVehicle&&data.PilotCandidate(worker.id)==null?data.machines.Exists(m=>m.IsCar&&m.owner==worker.id)?Text("Já instalado no seu carro.","Already installed on your car."):Text("Melhoria do carro térmico: compre o carro antes.","Upgrade for the thermal car: buy the car first."):ownsWater?Text("Você já tem a sua. É uma por jogador; melhore no painel B.","You already own yours. One per player; upgrade it in panel B."):MachineDescription((MachineKind)i),small);
                    GUI.enabled=here&&(i==(int)MachineKind.AutomaticThermalVehicle?data.PilotCandidate(worker.id)!=null:data.machines.Count<64&&!ownsWater)&&(session.snapshot.infiniteMoney||worker.money>=spec.price);if(Button(384,y+22,130,"$ "+spec.price))session.Send(new Command{kind="auto/buy",value=i});GUI.enabled=true;
                }
                GUI.EndScrollView();
                Label(420,672,750,here?Text("Depois de comprar, abra Minhas máquinas para posicionar.","After buying, open My machines to place it."):Text("Para comprar, use o computador de equipamentos na base.","To buy, use the equipment computer at base."),small);return;
            }
            Label(420,102,650,"MINHAS MÁQUINAS",heading);if(Button(705,148,130,"Mapa · M"))OpenAutomationMap(autoSelected,false);if(Button(845,148,315,"Comprar máquinas"))panel="autoshop";
            autoScroll=GUI.BeginScrollView(new Rect(415,205,270,292),autoScroll,new Rect(0,0,245,Mathf.Max(292,data.machines.Count*61)));
            for(int i=0;i<data.machines.Count;i++){var m=data.machines[i];var style=new GUIStyle(button){fontSize=12,padding=new RectOffset(8,5,5,5)};if(GUI.Button(new Rect(0,i*61,242,55),"#"+m.id+" "+data.rules.specs[(int)m.kind].title+"\n"+(m.packed?"NO INVENTÁRIO":m.message),style)){autoSelected=m.id;selectedPlant=m.plant;PlayClick();}}
            GUI.EndScrollView();var machine=data.Find(autoSelected);if(machine==null){Label(705,225,450,"Compre a linha de água no computador de equipamentos.\n\n1 · Coloque a usina de energia numa rocha limpa.\n2 · Coloque a usina de água e o terminal por perto. O cano se liga sozinho.\n3 · Coloque o quebrador. Ele acha gelo e a água é vendida sem você fazer nada.\n\nO purificador é opcional e vale mais que o dobro por litro.\nB abre este painel fora da central.");return;}
            var s=data.rules.specs[(int)machine.kind];bool owner=machine.owner==worker.id||worker.id==0,near=Vector3.Distance(worker.position,machine.position+Vector3.up*.6f)<(machine.IsPlant?s.radius+1.6f:4);
            Box(new Rect(420,505,260,79),new Color(.055f,.105f,.14f));
            GUI.Label(new Rect(430,508,240,19),Text("O QUE FAZ","WHAT IT DOES"),small);
            GUI.Label(new Rect(430,528,240,53),MachineDescription(machine.kind),small);
            Label(705,195,460,s.title+"  #"+machine.id,heading);string info=machine.message+"\nOperador responsável: "+(machine.owner+1);
            if(machine.IsPlant){int[] tiers=new int[4];foreach(var c in data.machines)if(!c.packed&&c.UsesPower&&c.plant==machine.id||c.kind==MachineKind.Belt&&!c.packed&&previewEngine!=null&&previewEngine.Root(c)?.id==machine.id)tiers[c.EffectivePriority]++;info+="\nConsumidores · alta "+tiers[1]+" · média "+tiers[2]+" (reserva 25%) · baixa "+tiers[3]+" (reserva 50%)";}
            if(machine.IsPlant)info+="\nEstoque: "+machine.stock.ToString("F2")+" / "+s.stock+" m³\nEnergia: "+machine.energy.ToString("F2")+" / "+s.energy+" kWh\nUsando "+machine.consumedKW.ToString("F0")+" de "+s.outputKW.ToString("F0")+" kW · gerando "+machine.generatedKW.ToString("F0")+" kW";
            if(machine.IsMobile)info+="\nBateria: "+machine.battery.ToString("F3")+" / "+s.battery+" kWh"+(machine.IsBreaker?"\nCarga: "+machine.cargo.ToString("F2")+" / "+s.cargo+" m³":"");
            if(machine.kind==MachineKind.Belt){double load=0;foreach(var lot in data.lots)if(lot.belt==machine.id)load+=lot.ice;info+="\nDestino: #"+machine.next+" · velocidade "+data.rules.beltSpeed+" m/s\nEm trânsito: "+load.ToString("F2")+" / "+data.rules.beltCapacity+" m³ · "+data.rules.beltKW+" kW";}
            if(machine.IsWater){
                info=machine.message;
                if(machine.kind==MachineKind.Seller)info+="\nGanho atual: $ "+machine.saleRate.ToString("N0")+" por minuto\nTotal: $ "+machine.revenue.ToString("N0")+" · "+machine.soldLitres.ToString("N0")+" L\nPor litro: $ "+data.rules.rawPrice.ToString("F2")+" bruta · $ "+data.rules.purePrice.ToString("F2")+" purificada";
                else if(machine.IsWaterPlant)info+="\nGelo: "+machine.stock.ToString("F1")+" / "+s.stock.ToString("F0")+" m³\nDerrete até "+(AutomationEngine.WaterRate(s,machine)*60).ToString("F1")+" m³ de gelo por minuto\nÁgua esperando: "+machine.rawWater.ToString("F0")+" L";
                else info+="\nÁgua esperando: "+machine.rawWater.ToString("F0")+" L\nPurificada até agora: "+machine.processedLitres.ToString("N0")+" L";
            }
            Label(705,245,460,info,small);GUI.enabled=owner;
            if(machine.packed){if(Button(705,415,450,"Posicionar · preserva todos os recursos"))BeginPlacement(machine);UpgradeButton(machine,461,worker,owner);}
            else {
                if(Button(705,365,140,machine.on?"Pausar":"Ligar"))session.Send(new Command{kind="auto/toggle",value=machine.id});
                if(machine.UsesPower&&Button(855,365,150,(machine.priority==0?"Auto: ":"Energia: ")+MachineState.PriorityName(machine.EffectivePriority)))session.Send(new Command{kind="auto/priority",value=machine.id,target=(machine.priority+1)%4});
                GUI.enabled=owner&&near;if(Button(1015,365,145,"Recolher"))session.Send(new Command{kind="auto/pack",value=machine.id});GUI.enabled=owner;
                if(machine.IsPlant){GUI.enabled=owner&&near&&worker.iceCargo>0&&machine.stock<s.stock;if(Button(705,425,450,"Entregar gelo manual · "+worker.iceCargo.ToString("F2")+" m³"))session.Send(new Command{kind="auto/feed",value=machine.id});GUI.enabled=true;Label(705,472,450,"Alimenta sozinha tudo a até "+AutomationEngine.PowerReach.ToString("F0")+" m, queimando gelo dos quebradores. Para acelerar, colete gelo com F e entregue aqui.",small);UpgradeButton(machine,540,worker,owner);}
                if(machine.IsRobot){
                    var plants=data.machines.FindAll(m=>m.IsPlant&&!m.packed);
                    UpgradeButton(machine,416,worker,owner);
                    GUI.enabled=owner&&!machine.automaticArea;if(Button(705,461,220,machine.automaticArea?"Procura gelo sozinho":"Procurar sozinho"))session.Send(new Command{kind="auto/automatic",value=machine.id});GUI.enabled=owner;
                    if(Button(935,461,220,"Marcar no mapa"))OpenAutomationMap(machine.id,true);
                    if(Button(705,510,450,"Usina de energia: "+(machine.plant==0?"nenhuma":"#"+machine.plant))&&plants.Count>0)session.Send(new Command{kind="auto/link",value=machine.id,target=Cycle(machine.plant,plants)});
                    GUI.enabled=owner&&near&&machine.IsBreaker&&machine.cargo>0&&worker.iceCargo<data.rules.manualCargo;
                    if(machine.IsBreaker&&Button(705,558,450,"Recuperar carga manualmente"))session.Send(new Command{kind="auto/recoverCargo",value=machine.id});
                }
                if(machine.IsDrone){
                    var stations=data.machines.FindAll(m=>m.IsDroneStation&&!m.packed);
                    if(Button(705,416,450,"Estação: "+(selectedPlant==0?"selecione":"#"+selectedPlant)))selectedPlant=Cycle(selectedPlant,stations);
                    if(Button(705,510,210,"Associar"))session.Send(new Command{kind="auto/link",value=machine.id,target=selectedPlant});
                    if(Button(930,510,230,"Marcar limpeza"))OpenAutomationMap(machine.id,true);
                    Label(705,558,450,"Voa sobre o relevo e derrete de cima para baixo. Gera dinheiro e progresso, não gelo.",small);
                }
                if(machine.IsCar||machine.IsSaucer){
                    var docks=data.machines.FindAll(m=>m.IsVehicleDock&&!m.packed);
                    if(Button(705,416,450,"Estação de atracação: #"+machine.chargeStation))session.Send(new Command{kind="auto/vehicleLink",value=machine.id,target=Cycle(machine.chargeStation,docks)});
                    GUI.enabled=near||machine.operatorSlot==worker.id+1;if(Button(705,461,450,machine.operatorSlot==worker.id+1?"Desembarcar · G":machine.operatorSlot>0?"Cabine ocupada":"Embarcar na cabine · G")){session.Send(new Command{kind="auto/operate",value=machine.id});panel="";Lock(true);}GUI.enabled=owner;
                    int help=520;if(machine.IsCar){
                        if(machine.HasAutopilot){if(Button(705,506,220,"Piloto: "+(machine.autoMode?"ligado":"desligado")))session.Send(new Command{kind="auto/pilot",value=machine.id});if(Button(935,506,220,"Área no mapa · M"))OpenAutomationMap(machine.id,true);help=546;}
                        else{Label(705,506,450,"Sem piloto automático · à venda no computador de equipamentos.",small);help=528;}
                    }
                    Label(705,help,450,"Bateria própria: "+machine.battery.ToString("F2")+" / "+s.battery+" kWh\n"+(machine.IsSaucer?"WASD voar · Espaço subir · Ctrl descer · mouse feixe":"WASD dirigir · mouse mirar/disparar")+"\nR conectar/soltar recarga · G sair",small);
                }
                if(machine.IsVehicleDock){var power=data.machines.FindAll(m=>m.IsPlant&&!m.packed);if(Button(705,416,450,"Energia da usina: #"+machine.plant))session.Send(new Command{kind="auto/power",value=machine.id,target=Cycle(machine.plant,power)});Label(705,470,450,"Uma vaga para carro térmico.\nRecarga física: "+s.chargeKW+" kW, limitada pela usina.\nDirigindo, alinhe e pressione R para conectar.",small);}
                if(machine.IsDroneStation){
                    var power=data.machines.FindAll(m=>m.IsPlant&&!m.packed);
                    if(Button(705,416,450,"Energia da usina: #"+machine.plant))session.Send(new Command{kind="auto/power",value=machine.id,target=Cycle(machine.plant,power)});
                    int docked=0;foreach(var d in data.machines)if(d.IsDrone&&d.plant==machine.id)docked++;
                    Label(705,470,450,"Drones associados: "+docked+" / "+s.docks+"\nRecarga: "+s.chargeKW.ToString("F0")+" kW por plataforma, consumidos da usina.",small);
                }
                if(machine.IsWater){
                    var power=data.machines.FindAll(m=>m.IsPlant&&!m.packed);
                    if(Button(705,410,450,"Usina de energia: "+(machine.plant==0?"nenhuma por perto":"#"+machine.plant))&&power.Count>0)session.Send(new Command{kind="auto/power",value=machine.id,target=Cycle(machine.plant,power)});
                    if(machine.IsWaterPlant){
                        GUI.enabled=owner&&near&&worker.iceCargo>0&&machine.stock<s.stock;if(Button(705,455,450,"Entregar gelo manual · "+worker.iceCargo.ToString("F2")+" m³"))session.Send(new Command{kind="auto/feed",value=machine.id});GUI.enabled=owner;
                        UpgradeButton(machine,500,worker,owner);
                    }
                    Label(705,machine.IsWaterPlant?548:460,450,machine.kind==MachineKind.Seller?"Vende sozinho toda a água que chega.":"O cano se liga sozinho quando a próxima máquina está a até "+AutomationPlumbing.MaxReach.ToString("F0")+" m.",small);
                }
                if(machine.kind==MachineKind.Belt){if(Button(705,425,450,"Reconectar no encaixe atual")){var target=data.machines.Find(m=>m.id!=machine.id&&!m.packed&&(m.AcceptsIce||m.kind==MachineKind.Belt)&&Vector3.Distance(AutomationPorts.Outlet(machine),AutomationPorts.Inlet(m))<.4f);if(target!=null)session.Send(new Command{kind="auto/connect",value=machine.id,target=target.id});else Notify("Recolha e reposicione para alinhar os encaixes");}Label(705,490,450,"Trechos retos ou curvos transportam lotes reais. Ao recolher, os lotes ficam preservados com o módulo; trechos desconectados pausam.",small);}
            }GUI.enabled=true;float used=0,limit=0,income=0;int activeRobots=0;foreach(var node in data.machines)if(!node.packed&&node.on){if(node.IsPlant){used+=node.consumedKW;limit+=data.rules.specs[(int)node.kind].outputKW;}if(node.IsMobile)activeRobots++;income+=node.saleRate;}Label(420,595,750,"Energia: usando "+used.ToString("F0")+" de "+limit.ToString("F0")+" kW | "+activeRobots+(activeRobots==1?" robô ligado":" robôs ligados"),small);Label(420,620,750,"Linha de água: $ "+income.ToString("N0")+" por minuto | Total vendido: $ "+data.waterRevenue.ToString("N0")+" ("+data.waterSold.ToString("N0")+" L)",small);Label(420,665,750,"Gelo manual: "+worker.iceCargo.ToString("F2")+" / "+data.rules.manualCargo+" m³ · Posicionar: Q gira, roda do mouse curva, Esc cancela.",small);
        }
    }
}
