using UnityEngine;

namespace Hollow
{
    // Each resident owns a separate short route. Walk on one side of the
    // opening so a traveller can pass even if the resident has to give way.
    public sealed class Residents : MonoBehaviour
    {
        public static int Entries { get; private set; }
        public static int Exits { get; private set; }

        Transform player;
        Figures figure;
        Ward.Lot home;
        Vector3[] stops;
        int segment;
        float rest, pace, speed;
        bool inside, outbound, night;
        CapsuleCollider body;
        readonly Plane[] frustum=new Plane[6];

        // Call once after generating the town and its colliders.
        public static void Build(Transform hero)
        {
            Entries=Exits=0;
            Physics.SyncTransforms();
            var group=new GameObject("Embermere • quayside folk").transform;
            Residents Spawn(int kind,Vector3 feet,float yaw,string label){
                var root=new GameObject(label);
                root.transform.SetParent(group,false);
                root.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));
                root.layer=2; // Separate people from scenery so the ground probe ignores them.
                var body=root.AddComponent<CapsuleCollider>();
                body.radius=.37f;body.height=1.79f;body.center=Vector3.up*.91f;
                if(kind>=6)root.AddComponent<Rigidbody>().isKinematic=true;
                var actor=root.AddComponent<Residents>();
                actor.body=body;
                actor.player=hero;
                actor.figure=new GameObject("Appearance").AddComponent<Figures>();
                actor.figure.transform.SetParent(root.transform,false);
                actor.figure.Init(kind);
                return actor;
            }

            Spawn(3,new(10.52f,1.13f,.94f),90,"Sorting the catch");
            Spawn(5,new(11.88f,1.13f,.94f),-90,"Weighing the catch");
            Spawn(4,new(8.6f,1.13f,-15.2f),16,"Net keeper");

            void Walk(int lot,int kind,float along,float depth,bool leaving,float pace,float delay){
                var b=Ward.Lots[lot];
                float lane=Mathf.Sign(along)*.48f;
                Vector3 feet=b.World(lane,depth);
                Ground(ref feet);
                var a=Spawn(kind,feet,b.yaw+(leaving?180:0),"Resident • house "+b.id);
                a.home=b;
                a.stops=new[]{b.World(lane,-.28f),b.World(lane,-4.47f),b.World(along,-4.97f)};
                a.inside=depth>-3;
                a.outbound=leaving;
                a.pace=pace;
                a.rest=delay;
            }

            Walk(8,7,3.55f,-1.45f,true,1.22f,0);
            Walk(17,6,-3.1f,-4.32f,false,1.08f,0);
            Walk(18,9,2.6f,-.6f,true,1.35f,2.1f);
            Walk(19,8,-3.7f,-4.4f,false,1.18f,.76f);
            Walk(14,10,3.25f,-.72f,true,1.28f,1.34f);
            Walk(0,11,-2.7f,-4.43f,false,1.16f,0);
            Walk(5,12,3.38f,-1.9f,true,1.03f,0);
        }

        static bool Ground(ref Vector3 feet){
            if(!Physics.Raycast(feet+Vector3.up*.23f,Vector3.down,out var hit,
                .5f,1,QueryTriggerInteraction.Ignore) || hit.normal.y<.86f)return false;
            feet.y=hit.point.y;
            return true;
        }

        void LateUpdate(){
            if(Time.deltaTime<=0)return;
            bool dark=Weather.Night>(night ? .55f : .72f);
            if(dark!=night){
                night=dark;
                if(night){outbound=false;rest=0;}
            }
            float distance=(transform.position-player.position).sqrMagnitude;
            if(stops!=null)Step(Mathf.Min(Time.deltaTime,.12f));
            else{
                // Exchange shifts only out of sight and away from the traveller.
                // Include the whole working pose, even when the model is inactive.
                if(body.enabled==night && distance>4*4){
                    var view=Camera.main;
                    if(view){
                        GeometryUtility.CalculateFrustumPlanes(view,frustum);
                        var bounds=new Bounds(transform.position+Vector3.up,Vector3.one*2.3f);
                        if(!GeometryUtility.TestPlanesAABB(frustum,bounds) || distance>120*120){
                            body.enabled=!night;
                            figure.gameObject.SetActive(!night);
                        }
                    }
                }
                if(!body.enabled)return;
            }
            if(distance<120*120)figure.Pose(speed,0,0,true);
        }

        void Step(float dt){
            if(rest>0){rest-=dt;return;}
            var feet=transform.position;
            // A reversal changes only the destination within the current segment.
            // Segment advances exclusively on arrival at an interior waypoint.
            int target=outbound?segment+1:segment;
            var delta=stops[target]-feet;
            delta.y=0;
            if(delta.sqrMagnitude<.0004f){
                if(target==0 || target==stops.Length-1){
                    speed=0;
                    if(target==0 && night)return;
                    outbound=target==0;
                    rest=1.7f+Mathf.Repeat(Time.time*.61f+home.id,3.6f);
                }else segment=outbound?target:target-1;
                return;
            }

            var heading=Quaternion.LookRotation(delta);
            transform.rotation=Quaternion.RotateTowards(transform.rotation,heading,270*dt);
            float alignment=Mathf.Clamp01(Vector3.Dot(transform.forward,delta.normalized));
            speed=Mathf.MoveTowards(speed,pace*alignment,dt*4);
            if(speed<=0)return;

            var next=feet+Vector3.ClampMagnitude(delta,dt*speed);
            var gap=player.position-next;
            gap.y=0;
            var previous=player.position-feet;
            previous.y=0;
            // Yield by retracing this segment, never by stepping off the jetty.
            bool crowded=gap.sqrMagnitude<1.16f*1.16f && gap.sqrMagnitude<previous.sqrMagnitude;
            if(outbound && segment==0){
                var visitor=home.Local(player.position.x,player.position.z);
                if(visitor.y< -1.85f && visitor.y> -4.45f && Mathf.Abs(visitor.x)<1.25f &&
                   home.Local(feet.x,feet.z).y> -1.85f)crowded=true;
            }
            if(crowded || !Ground(ref next) ||
               Physics.CheckCapsule(next+Vector3.up*.46f,next+Vector3.up*1.48f,.36f,
                   1,QueryTriggerInteraction.Ignore)){
                // A visitor beside the hearth can occupy our resting spot.
                // Remain inside and retry after they move away.
                if(!(night && !outbound && segment==0 && home.Local(feet.x,feet.z).y> -1.85f))
                    outbound=!outbound;
                speed=0;
                rest=.28f;
                return;
            }
            transform.position=next;

            // Count only completed passages, once both feet clear the sill.
            float z=home.Local(next.x,next.z).y;
            if(inside && z< -3.55f){inside=false;Exits++;}
            else if(!inside && z> -2.45f){inside=true;Entries++;}
        }
    }
}
