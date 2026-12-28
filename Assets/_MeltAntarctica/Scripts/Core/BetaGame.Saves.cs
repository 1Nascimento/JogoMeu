using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    // Main menu around the saved expedition: continue it, start another one without losing it, bring an old one back.
    public sealed partial class BetaGame
    {
        // Automated runs (-batchmode) and tests never touch the files of the person who plays on this computer.
        public static string SaveFolderOverride;
        static string SaveFolder()=>SaveFolderOverride??(Application.isBatchMode?Path.Combine(Application.temporaryCachePath,"batch-saves"):Application.persistentDataPath);
        static readonly NumberFormatInfo ptNumbers=new NumberFormatInfo{NumberGroupSeparator=".",NumberDecimalSeparator=","};
        bool menuRead,menuHasSave,menuHasOld,newGameOnline;SaveInfo menuSave;List<SaveInfo> oldGames;Vector2 oldScroll;GUIStyle mainButton;
        void WriteSettings(){Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));File.WriteAllText(settingsPath,JsonUtility.ToJson(settings));}
        void ReadMenu()
        {
            if(menuRead)return;menuRead=true;menuHasSave=SaveArchive.Exists(savePath);menuSave=menuHasSave?SaveArchive.Peek(savePath):null;
            try{menuHasOld=SaveArchive.Any(savePath);}catch(Exception e){menuHasOld=false;Debug.LogException(e);}
        }
        string Describe(SaveInfo info)
        {
            var numbers=settings.english?NumberFormatInfo.InvariantInfo:ptNumbers;float percent=info.progress*100;
            // 100% only when everything is gone.
            string melted=percent>=100?"100":(percent<1?Mathf.Floor(percent*100)/100:Mathf.Floor(percent*10)/10).ToString(percent<1?"F2":"F1",numbers);
            return "$ "+info.money.ToString("N0",numbers)+" · "+melted+Text("% derretido","% melted");
        }
        bool MainButton(float x,float y,float w,float h,string text)
        {
            if(mainButton==null)mainButton=new GUIStyle(button){richText=true,fontSize=19};
            GUI.backgroundColor=new Color(1.6f,.75f,.3f);bool pressed=GUI.Button(new Rect(x,y,w,h),text,mainButton)&&!exoSpectator;GUI.backgroundColor=Color.white;Box(new Rect(x,y,5,h),new Color(1,.4f,.15f));if(pressed)PlayClick();return pressed;
        }
        void DrawMainMenu()
        {
            ReadMenu();float y=menuHasSave?330:360,narrow=menuHasOld?180:370;
            if(menuHasSave){
                string detail=menuSave==null?Text("Partida salva","Saved expedition"):Describe(menuSave);
                if(MainButton(70,y,370,64,"<b>"+Text("Continuar","Continue")+"</b>\n<size=15>"+detail+"</size>"))StartGame(false,true);y+=72;
                if(Button(70,y,narrow,Text("Nova expedição","New expedition")))NewGame(false);
            }else if(MainButton(70,y,narrow,39,Text(menuHasOld?"Nova expedição":"Iniciar expedição solo",menuHasOld?"New expedition":"Start solo expedition")))NewGame(false);
            if(menuHasOld&&Button(260,y,180,Text("Partidas antigas","Old expeditions"))){oldGames=null;oldScroll=default;panel="oldgames";}
            y+=45;if(Button(70,y,370,Text("Criar sala LAN / IP","Host LAN / IP session")))NewGame(true);
            y+=45;if(Button(70,y,370,Text("Entrar em sala","Join session")))panel="join";
            y+=45;if(Button(70,y,180,Text("Configurações","Settings")))panel="settings";
            if(Button(260,y,180,Text("Créditos","Credits")))panel="credits";
            y+=45;if(Button(70,y,370,Text("Sair","Quit")))Application.Quit();
        }
        void NewGame(bool online)
        {
            newGameOnline=online;menuRead=false;ReadMenu();if(menuHasSave)panel="newgame";else StartGame(online,false);
        }
        void ConfirmNewGame()
        {
            // No copy, no new game: the saved expedition is only replaced once it is safe somewhere else.
            try{SaveArchive.Store(savePath);}catch(Exception e){Debug.LogException(e);Notify(Text("Não deu para guardar a partida atual. Nada foi apagado. ","Could not keep the current expedition. Nothing was erased. ")+e.Message);return;}
            StartGame(newGameOnline,false);
        }
        void DrawNewGame()
        {
            Label(420,135,650,Text("COMEÇAR OUTRA PARTIDA?","START ANOTHER EXPEDITION?"),heading);
            Label(420,205,720,Text("Você já tem uma partida salva:","You already have a saved expedition:"));
            Label(420,235,720,menuSave==null?Text("Partida salva","Saved expedition"):Describe(menuSave),heading);
            Label(420,295,720,Text("Se começar outra, esta sai do botão Continuar. Ela fica guardada em Partidas antigas, no menu, e você pode voltar a ela quando quiser.","If you start another one, this one leaves the Continue button. It is kept under Old expeditions, in the menu, and you can go back to it at any time."));
            if(MainButton(420,390,500,44,Text("Voltar e manter minha partida","Go back and keep my expedition")))panel="main";
            if(Button(420,446,500,Text("Guardar esta e começar outra","Keep this one and start another")))ConfirmNewGame();
        }
        void DrawOldGames()
        {
            if(oldGames==null)oldGames=SaveArchive.List(savePath);
            Label(420,135,650,Text("PARTIDAS ANTIGAS","OLD EXPEDITIONS"),heading);
            Label(420,185,720,oldGames.Count==0?Text("Nenhuma partida guardada pôde ser lida.","No kept expedition could be read."):Text("A partida recuperada vai para o botão Continuar. A atual fica guardada aqui no lugar dela.","The expedition you bring back goes to the Continue button. The current one is kept here in its place."));
            oldScroll=GUI.BeginScrollView(new Rect(420,250,770,370),oldScroll,new Rect(0,0,745,oldGames.Count*52));SaveInfo chosen=null;
            for(int i=0;i<oldGames.Count;i++){
                var game=oldGames[i];Label(0,i*52+8,560,game.played.ToString(settings.english?"yyyy-MM-dd HH:mm":"dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture)+"   ·   "+Describe(game));
                if(Button(575,i*52,165,Text("Recuperar","Bring back")))chosen=game;
            }
            GUI.EndScrollView();if(chosen!=null)RestoreGame(chosen);
        }
        void RestoreGame(SaveInfo chosen)
        {
            try{SaveArchive.Restore(savePath,chosen.path);Notify(Text("Partida recuperada. Use Continuar para jogar.","Expedition brought back. Use Continue to play."));panel="main";}
            catch(Exception e){Debug.LogException(e);Notify(Text("Não deu para recuperar. ","Could not bring it back. ")+e.Message);}
            menuRead=false;oldGames=null;
        }
    }
}
