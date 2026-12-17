using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    /// <summary>Local wildlife. Embermere advances this only while free to play.
    /// Death belongs to a site for this journey. Bodies are reusable across sites.</summary>
    public sealed class Wilds : MonoBehaviour
    {
        readonly struct Species
        {
            public readonly string name;
            public readonly int health, damage;
            public readonly float radius, height, speed, notice, reach, duration;
            public Species(string name,float radius,float height,float speed,int hp=0,int damage=0,
                           float notice=0,float reach=0,float duration=0){
                this.name=name;this.radius=radius;this.height=height;this.speed=speed;
                health=hp;this.damage=damage;this.notice=notice;this.reach=reach;this.duration=duration;
            }
        }
        // No health = protected wildlife. No notice radius = defensive only.
        static readonly Species[] types={
            new("Woodland deer",.36f,1.36f,5.6f),
            new("Wild boar",.42f,.94f,4.2f,64,13,0,2.25f,.80f),
            new("Red fox",.21f,.49f,5.1f),
            new("Mountain ibex",.36f,1.12f,4.4f,68,15,0,2.35f,.88f),
            new("Snow hare",.16f,.36f,4.8f),
            new("Snow wolf",.33f,.89f,5.2f,51,12,13,2.1f,.68f),
            new("Briar warden",.44f,1.98f,3.5f,75,17,12,2.55f,.92f),
            new("Drowned sentry",.39f,1.84f,3.9f,65,15,11,2.45f,.82f),
            new("Rime giant",.57f,2.52f,3.1f,99,23,13,2.95f,1.12f)
        };
        public static float Reach(int kind)=>types[kind].reach;

        sealed class Creature
        {
            public int kind, site, hp;
            public Species type=>types[kind];
            public Transform root, model;
            public BeastMotion motion;
            public WildSignal signal;
            public Vector3 home, goal;
            public bool engaged, returning, fleeing, interrupted;
            public float charge, cooldown, hit, lost, wander, elapsed;
        }
        const int Capacity=10;
        readonly List<Creature> active=new(Capacity), pool=new();
        readonly HashSet<int> defeated=new();
        readonly System.Random random=new(9071);
        Transform player, group;
        float refresh;
        static Vector3 Flat(Vector3 v){v.y=0;return v;}
        static float Distance(Vector3 a,Vector3 b)=>Flat(a-b).magnitude;
        float Roll()=> (float)random.NextDouble();

        public void Init(Transform player){
            this.player=player;
            if(!group)group=new GameObject("Wildlife and roaming foes").transform;
            ResetAll();
        }
        void OnDestroy(){if(group)Destroy(group.gameObject);}
        public void ResetAll(){defeated.Clear();Travel();}
        public void Travel(){
            while(active.Count>0)Release(active[active.Count-1]);
            Populate();
        }
        void Release(Creature a){
            a.root.gameObject.SetActive(false);
            active.Remove(a);pool.Add(a);
        }
        Creature Acquire(int kind){
            for(int i=0;i<pool.Count;i++){
                if(pool[i].kind!=kind)continue;
                var body=pool[i];pool.RemoveAt(i);return body;
            }
            var a=new Creature{kind=kind};
            var go=new GameObject(a.type.name){layer=2};
            a.root=go.transform;a.root.SetParent(group,false);
            var capsule=go.AddComponent<CapsuleCollider>();
            capsule.height=a.type.height;capsule.radius=a.type.radius;
            capsule.center=Vector3.up*(a.type.height*.5f+.03f);
            a.model=new GameObject("Appearance").transform;
            a.model.SetParent(a.root,false);
            if(kind<6)FaunaModel.Build(a.model,kind);
            else FoeModel.Build(a.model,kind);
            a.motion=a.model.gameObject.AddComponent<BeastMotion>();
            a.motion.Init(kind);
            if(a.type.health>0){
                a.signal=go.AddComponent<WildSignal>();
                a.signal.Init(kind);
            }
            return a;
        }
        static bool Refuge(Vector3 p)=>
            (p.x> -89&&p.x<42&&p.z> -73&&p.z<111)||Ward.Near(p.x,p.z,1.2f);
        static bool Ground(Vector3 p,float radius){
            if(p.y<.34f||Refuge(p)||Bankwork.OutcropBeds.Contains(Bankwork.Cell(p)))return false;
            if(Abs(p.x+666)<10.6f&&Abs(p.z-Valley.Branch(-666))<25)return false;
            if(p.z>=1589&&p.z<=2141&&Abs(p.x-Valley.Channel(p.z))<Headwaters.Breadth(p.z)+6)return false;
            // Keep the sphere clear of the ground even on the steep north trail.
            return !Physics.CheckSphere(p+Vector3.up*(radius*1.46f+.04f),radius,1,QueryTriggerInteraction.Ignore);
        }
        bool Clear(Vector3 p,float radius,Creature self){
            // The controller can push closer than our steering margin. Allow separation.
            float d=Distance(p,player.position);
            if(self==null){if(d<radius+1.45f)return false;}
            else if(d<radius+.43f&&d<=Distance(self.root.position,player.position))return false;
            foreach(var other in active){
                if(other==self)continue;
                var q=other.root.position;
                float gap=Distance(p,q);
                if(gap<radius+other.type.radius+.21f&&(self==null||gap<=Distance(self.root.position,q)))return false;
            }
            return Ground(p,radius);
        }
        bool Home(Vector3 origin,float radius,out Vector3 p){
            for(int i=0;i<25;i++){
                var s=origin+Quaternion.Euler(0,i*137.5f,0)*Vector3.forward*(.61f*Sqrt(i));
                p=Valley.At(s.x,s.z);
                if(Clear(p,radius,null)&&Normal(p).y>.74f)return true;
            }
            p=origin;return false;
        }
        static Vector3 Normal(Vector3 p)=>new Vector3(
            Valley.Height(p.x-.5f,p.z)-Valley.Height(p.x+.5f,p.z),1,
            Valley.Height(p.x,p.z-.5f)-Valley.Height(p.x,p.z+.5f)).normalized;
        void Populate(){
            refresh=.42f;
            for(int i=active.Count-1;i>=0;i--){
                var a=active[i];
                if(Distance(a.home,player.position)>59){Release(a);continue;}
                // Woodland refreshes trunk and rock colliders in LateUpdate after travel.
                // Recheck a resting body when those colliders first appear around it.
                var q=a.root.position;
                if(!a.engaged&&Distance(q,player.position)<27&&!Ground(q,a.type.radius)&&
                   Home(q,a.type.radius,out var free)){
                    a.root.position=a.goal=free;
                    if(Distance(q,a.home)<.6f)a.home=free;
                }
            }
            var sites=WildSites.All;
            for(int i=0;i<sites.Length&&active.Count<Capacity;i++){
                var site=sites[i];
                if(Distance(site.point,player.position)>49||defeated.Contains(i))continue;
                bool used=false;
                foreach(var body in active)if(body.site==i){used=true;break;}
                if(used||!Home(site.point,types[site.kind].radius,out var p))continue;
                var a=Acquire(site.kind);
                a.site=i;a.home=a.goal=p;a.hp=a.type.health;
                a.engaged=a.returning=a.fleeing=a.interrupted=false;
                a.charge=a.hit=a.lost=a.elapsed=0;a.cooldown=1.6f;a.wander=2+3*Roll();
                a.root.SetPositionAndRotation(p,Quaternion.Euler(0,360*Roll(),0));
                a.root.gameObject.SetActive(true);
                active.Add(a);Pose(a,0,.001f);
            }
        }
        static bool Visible(Vector3 a,Vector3 b)=>
            !Physics.Linecast(a+Vector3.up,b+Vector3.up,1,QueryTriggerInteraction.Ignore);
        Creature Find(Transform target){
            if(target)foreach(var a in active)if(a.root==target)return a;
            return null;
        }
        public string Title(Transform target)=>Find(target)?.type.name;
        public float Health(Transform target){
            var a=Find(target);
            return a==null||a.hp<=0?0:(float)a.hp/a.type.health;
        }
        public float Windup(Transform target)=>Find(target)?.charge??0;
        public Transform Target(float maxDistance){
            Transform best=null;
            var p=player.position;
            foreach(var a in active){
                if(a.hp<=0)continue;
                var q=a.root.position;
                float d=Distance(p,q);
                if(d>maxDistance||Abs(p.y-q.y)>Max(2.5f,d*.95f)||!Visible(p,q))continue;
                best=a.root;maxDistance=d;
            }
            return best;
        }
        public void Strike(Transform target,int damage){
            var a=Find(target);
            if(a==null||a.hp<=0||damage<=0)return;
            var p=player.position;var q=target.position;
            if(Distance(p,q)>3.25f||Abs(p.y-q.y)>2.5f||!Visible(p,q))return;
            a.hp-=damage;
            if(a.hp<=0){defeated.Add(a.site);Release(a);return;}
            a.engaged=true;a.returning=false;a.hit=1;a.lost=0;
            // The first early hit breaks a windup. Repeated swings cannot stun-lock a foe.
            if(a.charge>0&&a.charge<.58f&&!a.interrupted){
                a.charge=0;a.cooldown=.35f;a.interrupted=true;
            }
        }

        void Move(Creature a,Vector3 direction,float speed,float dt){
            var root=a.root;
            var p=root.position;
            float step=Min(direction.magnitude,speed*dt);
            if(step<.001f)return;
            var heading=Quaternion.LookRotation(direction);
            for(int i=0;i<7;i++){
                float turn=((i+1)/2)*31*((i%2==0)==(a.site%2==0)?1:-1);
                var rotate=Quaternion.Euler(0,turn,0)*heading;
                var q=p+rotate*Vector3.forward*step;
                q.y=Valley.Height(q.x,q.z);
                if(Abs(q.y-p.y)>.9f*step+.001f||Distance(q,a.home)>21||!Clear(q,a.type.radius,a))continue;
                root.rotation=Quaternion.RotateTowards(root.rotation,rotate,dt*(speed>2?460:145));
                if(Quaternion.Angle(root.rotation,rotate)<55)root.position=q;
                return;
            }
            a.wander=0;
        }
        void Roam(Creature a,Vector3 delta,float dt){
            float d=delta.magnitude;
            if(a.type.health==0){
                if(d<5&&Visible(a.root.position,player.position))a.fleeing=true;
                if(d>10)a.fleeing=false;
                if(!a.fleeing&&d>9&&Distance(a.home,player.position)<6)return;
                if(a.fleeing){
                    Move(a,-delta,a.type.speed,dt);
                    a.wander=0;return;
                }
            }
            if(a.returning||Distance(a.root.position,a.home)>7){
                if(Distance(a.root.position,a.home)>.6f){
                    Move(a,Flat(a.home-a.root.position),2.65f,dt);return;
                }
                a.returning=false;a.cooldown=1;a.wander=0;
            }
            a.wander-=dt;
            if(a.wander<=0){
                a.goal=a.home+Quaternion.Euler(0,Roll()*360,0)*Vector3.forward*(1+Roll()*3);
                a.wander=5+6*Roll();
            }
            if(Distance(a.goal,a.root.position)>.16f)Move(a,Flat(a.goal-a.root.position),.88f,dt);
        }
        int Think(Creature a,float dt){
            var p=a.root.position;var feet=player.position;
            var delta=Flat(feet-p);
            float d=delta.magnitude;
            var type=a.type;
            a.hit=Max(0,a.hit-4*dt);a.cooldown-=dt;
            if(!a.engaged&&!a.returning&&d<type.notice&&Distance(a.home,feet)<18&&
               !Refuge(feet)&&Visible(p,feet))a.engaged=true;
            if(!a.engaged){Roam(a,delta,dt);return 0;}
            bool clear=Visible(p,feet);
            a.lost=clear?0:a.lost+dt;
            if(d>18||Distance(a.home,feet)>20||a.lost>2.5f||Refuge(feet)){
                a.engaged=a.interrupted=false;a.returning=true;
                a.hp=type.health;a.charge=0;return 0;
            }
            if(a.charge>0){
                a.charge+=dt/type.duration;
                if(a.charge>=1){
                    a.charge=0;a.cooldown=1.24f;a.interrupted=false;
                    if(clear&&d<=type.reach&&Abs(p.y-feet.y)<2.35f&&
                       feet.y-Valley.Height(feet.x,feet.z)<.78f)return type.damage;
                }
            }else if(d<type.reach-.32f&&clear){
                if(d>.01f)a.root.rotation=Quaternion.RotateTowards(a.root.rotation,Quaternion.LookRotation(delta),470*dt);
                if(a.cooldown<=0&&Vector3.Dot(a.root.forward,delta.normalized)>.75f)a.charge=.001f;
            }else if(a.cooldown<.95f)Move(a,delta,type.speed,dt);
            return 0;
        }
        static void Pose(Creature a,float speed,float dt){
            if(a.kind<6){
                var slope=Quaternion.FromToRotation(Vector3.up,Normal(a.root.position));
                a.model.rotation=slope*a.root.rotation;
            }
            a.motion.Pose(speed,a.charge,a.hit,dt);
            if(a.signal)a.signal.Show(a.charge,a.hit,dt);
        }
        public void Tick(float dt,System.Action<int> hurtPlayer){
            if(dt<=0)return;
            refresh-=dt;
            if(refresh<=0)Populate();
            int damage=0;
            foreach(var a in active){
                a.elapsed+=Min(dt,.1f);
                var p=a.root.position;
                if(Distance(p,player.position)>24&&a.elapsed<.15f)continue;
                float step=a.elapsed;a.elapsed=0;
                damage+=Think(a,step);
                Pose(a,Distance(p,a.root.position)/step,step);
            }
            // Death may call Travel synchronously and replace the active list.
            if(damage>0)hurtPlayer?.Invoke(damage);
        }
    }
}
