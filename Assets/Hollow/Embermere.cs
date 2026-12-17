using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

namespace Hollow
{
    /// <summary>Single-scene prototype. No project input map edits or cross-session saves.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class Embermere : MonoBehaviour
    {
        Traveler hero;
        Figures player, keeper, stag;
        Transform foe, shrine, trail;
        Weather weather;
        Wilds wilds;
        bool waitForRelease;
        Camera view;
        Light hearth;
        Material ember;
        Vector3 spawn, den;
        readonly Color amber = new(1,.46f,.09f);
        readonly Color violet = new(.73f,.26f,1);
        Figures Actor(string label,int kind,float x,float z,float yaw){
            var root=new GameObject(label).transform;
            root.position=Valley.At(x,z)+Vector3.up*(kind==0?.16f:.025f);
            root.rotation=Quaternion.Euler(0,yaw,0);
            if(kind!=0){
                root.gameObject.layer=2;
                var body=root.gameObject.AddComponent<CapsuleCollider>();
                body.height=1.8f;body.radius=kind==1?.32f:.46f;body.center=Vector3.up*.92f;
            }
            var fig=new GameObject("Appearance").AddComponent<Figures>();
            fig.transform.SetParent(root,false);
            fig.Init(kind);
            return fig;
        }
        void Start(){
            view=GetComponent<Camera>();view.fieldOfView=54;view.farClipPlane=8500;
            var sun=FindAnyObjectByType<Light>();
            sun.transform.rotation=Quaternion.Euler(33,-42,0);
            sun.useColorTemperature=false;
            RenderSettings.sun=sun;
            RenderSettings.skybox=new Material(Resources.Load<Shader>("HighSky"));
            new Valley().Build();
            trail=new GameObject("Lantern road waypoint").transform;
            player=Actor("Wayfarer",0,-26,-127,20);
            keeper=Actor("Iven",1,-13.95f,-3,188);
            stag=Actor("The Thornhart",2,Valley.Road(Valley.HuntZ),Valley.HuntZ,180);
            foe=stag.transform.parent; den=foe.position;
            shrine=new GameObject("Beacon").transform; shrine.position=Valley.At(Valley.Road(Valley.BeaconZ),Valley.BeaconZ);
            hero=player.transform.parent.gameObject.AddComponent<Traveler>();
            spawn=hero.transform.position;
            Physics.SyncTransforms();
            hero.Init(view,player.transform);
            view.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
            weather=new GameObject("Mountain weather").AddComponent<Weather>();
            weather.Init(hero.transform,sun);
            Residents.Build(hero.transform);
            new GameObject("Woods and meadows").AddComponent<Woodland>().Init(hero.transform);
            ember=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ember.EnableKeyword("_EMISSION");
            Votive.Beacon(shrine,ember);
            hearth=shrine.gameObject.AddComponent<Light>();hearth.type=LightType.Point;
            hearth.range=8;hearth.color=amber;
            Ignite(false);
            Begin();
        }
        void Ignite(bool lit){
            ember.color=lit?amber:new Color(.13f,.27f,.36f);
            ember.SetColor("_EmissionColor",lit?amber*5:Color.black);
            hearth.intensity=lit?9:0;
        }

        enum Quest { FindKeeper, Hunt, Rekindle, Home, Complete }
        Quest stage;
        Folio ui;
        Transform iv;
        AudioSource audioSource;
        AudioClip chime, rush, thud, growl;
        LineRenderer warning,arc;
        const float Telegraph=.98f, Reach=3.25f, Swing=.55f;
        float hp=100, spirit=100, windUp, recovery, swing, flash, hurt, enemyStride, backlash, banner;
        bool resolved, paused, herb, inside, swinging;
        float originalTime;
        Crossing crossing;
        int line;
        Transform bloom;
        Vector3 mark;
        Vector3 Feet=>hero.transform.position;
        static float Flat(Vector3 a,Vector3 b){a.y=b.y;return Vector3.Distance(a,b);}
        void Begin(){
            originalTime=Time.timeScale;
            crossing=gameObject.AddComponent<Crossing>();crossing.Init();
            iv=keeper.transform.parent;
            ui=gameObject.AddComponent<Folio>();ui.view=view;ui.showHints=true;
            ui.PrepareAtlas();
            wilds=gameObject.AddComponent<Wilds>();
            wilds.Init(hero.transform);
            ui.enemy=foe;
            warning=Ribbon("Warning • fracture",violet,.065f,true);
            arc=Ribbon("Sun sweep",amber,.065f,false);
            audioSource=gameObject.AddComponent<AudioSource>();
            chime=Tone(659,1f,1.01f);rush=Tone(330,.25f,.25f);
            thud=Tone(136,.32f,.21f);growl=Tone(67,.85f,1.8f);
            bloom=new GameObject("Starbloom").transform;
            bloom.position=Valley.At(-20,10);
            Votive.Flower(bloom,ember);
            CursorMode();
            Notify("E M B E R M E R E",4);
        }
        AudioClip Tone(float pitch,float seconds,float end){
            const int rate=24000;
            float[] samples=new float[(int)(seconds*rate)];float phase=0;
            for(int i=0;i<samples.Length;i++){
                float t=(float)i/samples.Length;
                phase+=2*Mathf.PI*pitch*Mathf.Lerp(1,end,t)/rate;
                samples[i]=(.52f*Mathf.Sin(phase)+.18f*Mathf.Sin(phase*2.006f)+.12f*Mathf.Sin(phase*3.008f))
                    *Mathf.Clamp01(t*35)*(1-t)*(1-t);
            }
            var clip=AudioClip.Create("Valley tone",samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        void Sound(AudioClip clip,float pitch=1){
            audioSource.pitch=pitch; audioSource.PlayOneShot(clip,.55f);
        }
        LineRenderer Ribbon(string label,Color color,float width,bool loop){
            var lr=new GameObject(label).AddComponent<LineRenderer>();
            lr.positionCount=48;lr.loop=loop;lr.widthMultiplier=width;lr.enabled=false;
            lr.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=color*2.5f};
            return lr;
        }
        void Notify(string text,float seconds=3){ui.notice=text;banner=seconds;}
        void CursorMode(){
            hero.Frozen=paused||ui.MapOpen||line!=0;
            Cursor.lockState=hero.Frozen?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=hero.Frozen;
        }
        void OnDestroy(){
            if(!ui)return;
            Time.timeScale=originalTime; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
        void Pause(bool value){
            paused=ui.paused=value;Time.timeScale=value?0:originalTime;CursorMode();
        }
        void CloseChart(int stop){
            ui.CloseMap();
            Time.timeScale=originalTime;
            waitForRelease=true;
            CursorMode();
            if(stop<0)return;
            // Clear stale attack arcs and locks without advancing the story.
            ResetFight();
            hero.Warp(Journey.Stop(stop,out float yaw),yaw);
            wilds.Travel();
            Notify(Journey.Names[stop]);
            ShowObjective();
        }
        void ResetFight(){
            windUp=backlash=swing=hurt=flash=enemyStride=0;
            warning.enabled=arc.enabled=swinging=false;
            foe.position=den;foe.rotation=Quaternion.Euler(0,180,0);recovery=.6f;
            if(stage<=Quest.Hunt)spirit=100;
            hero.Focus=null;
        }
        void Restart(){
            stage=Quest.FindKeeper;line=0;ui.dialogue=null;
            bloom.gameObject.SetActive(true);herb=false;
            foe.gameObject.SetActive(true);weather.Storm=false;
            Ignite(false);hp=100;ResetFight();
            weather.Dawn();hero.ResetView();
            hero.Warp(spawn);wilds.ResetAll();Notify("A new journey begins");
        }
        void ReturnToShore(bool defeated){
            ResetFight();
            if(defeated)hp=100;
            var safe=stage==Quest.FindKeeper?spawn:Valley.At(-16,9)+Vector3.up*.15f;
            hero.Warp(safe,stage==Quest.Home?170f:stage==Quest.FindKeeper?20f:0f);
            wilds.Travel();
            Notify(defeated?"Iven's flame draws you back to the village.":"Back on the lantern road");
        }

        void Talk(){
            hero.Face(iv.position);
            if(stage==Quest.FindKeeper){
                line++;
                if(line==1)ui.dialogue="The north arch has gone dark. My sister steers the last ferry home by its light. The Thornhart stole the flame.";
                if(line==2)ui.dialogue="Follow the lanterns north. Jump as the violet ring thickens, or sprint clear. Take the flame to the arch, then come back to me.";
                if(line>=3){
                    stage=Quest.Hunt;weather.Storm=true;line=0;ui.dialogue=null;
                    Sound(chime);Notify("Follow the west shore   /   Tab to focus",4);
                }
            } else if(stage==Quest.Home){
                if(line==0){line=1;ui.dialogue="The light’s back. My sister can steer for home now. Take my brass sun as a token. You’ll always find a hearth here.";}
                else{
                    stage=Quest.Complete;line=0;ui.dialogue=null;hp=100;
                    Sound(chime,1.5f);Notify("The Last Lantern   /   Brass Sun earned",7);
                }
            } else if(line==0){
                line=1;
                ui.dialogue=stage==Quest.Complete?"A thousand thanks, wayfarer. Rest here as long as you like.":
                   stage==Quest.Hunt?(herb?"Follow the brass lanterns north to the Thornhart.":"Look for a starbloom by the bell tower. It will mend you. The Thornhart waits beyond it."):"Set the flame in the stone at the north arch. We still have time.";
            } else {line=0;ui.dialogue=null;}
            CursorMode();
        }
        void Interact(){
            if(line!=0||Flat(Feet,iv.position)<3.3f){Talk();return;}
            if(!herb&&Flat(Feet,bloom.position)<2.4f){
                herb=true;bloom.gameObject.SetActive(false);hp=100;Sound(chime,1.33f);
                Notify("Starbloom   /   Health restored");return;
            }
            if(stage==Quest.Rekindle&&Flat(Feet,shrine.position)<3.5f){
                stage=Quest.Home;Ignite(true);weather.Storm=false;Sound(chime);
                Notify("The beacon burns again",4);
            }
        }
        void Wounded(int damage){
            hp-=damage;hurt=1;Sound(thud,.8f);
            if(hp<=0)ReturnToShore(true);
        }
        Transform Combatant(float range){
            if(hero.Focus &&
               (hero.Focus==foe?stage==Quest.Hunt:wilds.Health(hero.Focus)>0))return Flat(Feet,hero.Focus.position)<=range?hero.Focus:null;
            if(stage==Quest.Hunt&&Flat(Feet,foe.position)<=range)return foe;
            return wilds.Target(range);
        }
        void Strike(){
            if(swinging)return;
            swinging=true;resolved=false;swing=0;Sound(rush);
            var target=Combatant(4.8f);
            if(target)hero.Face(target.position);
        }
        void Fight(float dt){
            hurt=Mathf.Max(0,hurt-dt*3);flash=Mathf.Max(0,flash-dt*4);
            backlash=Mathf.Max(0,backlash-dt);
            float d=Flat(Feet,foe.position);
            if(swinging){
                swing+=dt/Swing;
                if(!resolved&&swing>=.44f){
                    resolved=true;
                    var target=Combatant(Reach);
                    if(target&&target!=foe){
                        hero.Face(target.position);
                        float before=wilds.Health(target);
                        string name=wilds.Title(target);
                        wilds.Strike(target,18);
                        float after=wilds.Health(target);
                        if(after<before)Sound(thud,1.35f);
                        if(after<=0){
                            hero.Focus=null;
                            Notify(name+" defeated",1.9f);
                        }
                    }
                    else if(target==foe&&stage==Quest.Hunt&&d<Reach&&Mathf.Abs(foe.position.y-Feet.y)<2.5f&&
                       !Physics.Linecast(Feet+Vector3.up,foe.position+Vector3.up,1,QueryTriggerInteraction.Ignore)){
                        hero.Face(foe.position);flash=1;spirit=Mathf.Max(0,spirit-(windUp>0?9:18));Sound(thud,1.6f);
                        if(spirit<=0){
                            stage=Quest.Rekindle;hero.Focus=null;warning.enabled=false;windUp=0;
                            foe.gameObject.SetActive(false);Sound(chime,.8f);
                            Notify("Flame recovered   /   Light the north beacon",4);
                        }
                    }
                }
                if(swing>=1){swing=0;swinging=false;}
            }
            arc.enabled=swing>.17f&&swing<.83f;
            if(arc.enabled){
                arc.widthMultiplier=.085f*Mathf.Sin(swing*Mathf.PI);
                for(int i=0;i<48;i++){
                    float u=i/47f;
                    arc.SetPosition(i,Feet+Vector3.up*(1.3f-u*.6f)+
                        Quaternion.AngleAxis(170-290*swing-u*91,Vector3.up)*hero.transform.forward*2.35f);
                }
            }
            if(stage!=Quest.Hunt)return;
            if(d>17&&hero.Focus==foe)hero.Focus=null;
            recovery-=dt;
            var prev=foe.position;
            if(windUp>0){
                windUp-=dt;
                warning.widthMultiplier=.05f+.055f*(1-windUp/Telegraph);
                if(windUp<=0){
                    warning.enabled=false;backlash=.5f;recovery=1.15f;Sound(thud,.8f);
                    if(!Physics.Linecast(Feet+Vector3.up,mark+Vector3.up,1,QueryTriggerInteraction.Ignore)&&Flat(Feet,mark)<3.45f&&Feet.y-Valley.Height(Feet.x,Feet.z)<.82f){
                        hp-=34;hurt=1;
                        if(hp<=0){ReturnToShore(true);return;}
                    }
                }
            } else if(backlash<=0){
                bool engage=d<12.5f&&Flat(Feet,den)<13;
                Vector3 goal=engage?Feet:den;
                var delta=Vector3.ProjectOnPlane(goal-foe.position,Vector3.up);
                if(delta.sqrMagnitude>.01f)
                    foe.rotation=Quaternion.RotateTowards(foe.rotation,Quaternion.LookRotation(delta),dt*460);
                if(engage&&d<2.95f&&recovery<=0){
                    windUp=Telegraph;mark=foe.position;Sound(growl);
                    warning.enabled=true;
                    for(int i=0;i<48;i++){
                        var q=mark+Quaternion.Euler(0,i*7.5f,0)*Vector3.forward*3.45f;
                        warning.SetPosition(i,Valley.At(q.x,q.z)+Vector3.up*.1f);
                    }
                }
                if(delta.magnitude>(engage?1.65f:.05f)){
                    var q=Vector3.MoveTowards(foe.position,foe.position+delta,dt*(engage?3.45f:2.6f));
                    if(Valley.Height(q.x,q.z)>.14f &&
                       !Physics.SphereCast(foe.position+Vector3.up,.43f,delta.normalized,out _,Flat(foe.position,q),1,QueryTriggerInteraction.Ignore))
                        foe.position=Valley.At(q.x,q.z);
                }
            }
            enemyStride=Flat(prev,foe.position)/Mathf.Max(.0001f,dt);
        }

        // Near-field ambient occlusion at boot contact, independent of the shadow cascade.
        void LateUpdate(){
            Shader.SetGlobalVector("_Boots",Feet);
            Shader.SetGlobalVector("_KeeperFeet",iv.position);
            Shader.SetGlobalVector("_HartFeet",foe.gameObject.activeSelf?foe.position:Vector3.down*300);
        }
        void Update(){
            var k=Keyboard.current;var m=Mouse.current;var g=Gamepad.current;
            bool cancel=k?.escapeKey.wasPressedThisFrame==true||g?.startButton.wasPressedThisFrame==true;
            bool mapKey=k?.mKey.wasPressedThisFrame==true;
            if(ui.MapOpen){
                int destination=mapKey||cancel?-2:ui.ReadMap();
                if(destination!=-1)CloseChart(destination);
                return;
            }
            if(mapKey&&!paused&&line==0){
                ui.OpenMap(Feet);
                Time.timeScale=0;
                CursorMode();
                return;
            }
            if(cancel){
                if(line!=0){line=0;ui.dialogue=null;CursorMode();}
                else Pause(!paused);
                return;
            }
            if(paused){
                if(k?.enterKey.wasPressedThisFrame==true||g?.buttonNorth.wasPressedThisFrame==true){Pause(false);Restart();}
                if(k?.f10Key.wasPressedThisFrame==true){
                    #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
                    #else
                    Application.Quit();
                    #endif
                }
                return;
            }
            float dt=Time.deltaTime;
            bool use=k?.eKey.wasPressedThisFrame==true||g?.buttonWest.wasPressedThisFrame==true;
            if(use)Interact();
            if(line==0){
                if(hero.Focus && hero.Focus!=foe && (wilds.Health(hero.Focus)<=0||Flat(Feet,hero.Focus.position)>18))
                    hero.Focus=null;
                if(k?.rKey.wasPressedThisFrame==true||g?.dpad.up.wasPressedThisFrame==true) weather.Storm=!weather.Storm;
                if(k?.hKey.wasPressedThisFrame==true||g?.dpad.down.wasPressedThisFrame==true) ui.showHints=!ui.showHints;
                if(k?.bKey.wasPressedThisFrame==true||g?.selectButton.wasPressedThisFrame==true) ReturnToShore(false);
                if(Feet.y<-.48f||Feet.x< -1300||Feet.x>2300||Feet.z< -1800||Feet.z>2700)ReturnToShore(false);
                if(k?.tabKey.wasPressedThisFrame==true||g?.rightStickButton.wasPressedThisFrame==true){
                    if(hero.Focus)hero.Focus=null;
                    else {
                        hero.Focus=Combatant(17);
                        if(!hero.Focus)Notify("No target nearby",1.75f);
                    }
                }
                bool padAttack=g?.rightTrigger.isPressed==true;
                bool held=m?.leftButton.isPressed==true||padAttack;
                if(!held)waitForRelease=false;
                if(held&&!waitForRelease){
                    if(!padAttack&&Cursor.lockState!=CursorLockMode.Locked)CursorMode();
                    else Strike();
                }
                Fight(dt);
                wilds.Tick(dt,Wounded);
            }
            banner-=dt;
            ui.noticeTime=Mathf.Clamp01(banner);
            if(Flat(Feet,iv.position)<5){
                Vector3 dir=Vector3.ProjectOnPlane(Feet-iv.position,Vector3.up);
                if(dir.sqrMagnitude>.02f)iv.rotation=Quaternion.RotateTowards(iv.rotation,Quaternion.LookRotation(dir),dt*160);
            }
            player.Pose(hero.Frozen?0:hero.Speed,swing,hurt,hero.Grounded);
            keeper.Pose(0,0,0,true);
            if(spirit>0)stag.Pose(enemyStride,windUp>0?.43f*(1-windUp/Telegraph):backlash>0?1-backlash:0,flash,true);
            ShowObjective();
        }
        void ShowObjective(){
            crossing.Sail(stage>=Quest.Home,ui.completed,hero.transform,view);
            ui.location=Journey.Region(Feet);
            ui.completed=stage==Quest.Complete;ui.health=hp/100;
            ui.enemy=Combatant(17);
            bool hart=ui.enemy==foe;
            ui.enemyHealth=hart?spirit/100:wilds.Health(ui.enemy);
            ui.enemyName=hart?"Thornhart":wilds.Title(ui.enemy);
            ui.enemyHeight=hart?2.55f:ui.enemy?ui.enemy.GetComponent<CapsuleCollider>().height+.42f:0;
            ui.locked=hero.Focus!=null&&hero.Focus==ui.enemy;
            ui.warning=hart?windUp>0:wilds.Windup(ui.enemy)>0;
            ui.target=stage==Quest.Hunt?foe:stage==Quest.Rekindle?shrine:iv;
            ui.range=Vector3.Distance(Feet,ui.target.position);
            if(ui.range>85 && Feet.x<520 && Feet.z<1555 && Mathf.Abs(Feet.z-ui.target.position.z)>45){
                float z=Mathf.MoveTowards(Feet.z,ui.target.position.z,36);
                trail.position=Valley.At(Valley.Road(z),z);
                ui.target=trail;
            }
            ui.objective=stage switch{
                Quest.FindKeeper=>"Speak to Iven in the village.",
                Quest.Hunt=>"Defeat the Thornhart on the west shore.",
                Quest.Rekindle=>"Follow the west trail to the beacon.",
                Quest.Home=>"Return to Iven by the west road or [B].",
                _=>""
            };
            ui.prompt=Flat(Feet,iv.position)<3.3f?"[E]   Speak with Iven":
             !herb&&Flat(Feet,bloom.position)<2.4f?"[E]   Gather starbloom":
             Flat(Feet,shrine.position)<3.5f&&stage==Quest.Rekindle?"[E]   Return the flame":
             stage==Quest.FindKeeper&&Flat(Feet,foe.position)<11?"Speak to Iven on Bell Lane to begin the hunt.":
             ui.enemy && Flat(Feet,ui.enemy.position)<9&&!hero.Focus?"[Tab]   Focus     /     Hold left click to strike":
             null;
        }
    }
}
