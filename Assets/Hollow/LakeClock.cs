using System;

namespace Hollow
{
    // Scaled gameplay seconds. Pausing time also holds weather and the sun.
    public sealed class LakeClock
    {
        public const double HalfDay=1800, Cycle=2*HalfDay;
        readonly Random rng;
        double seconds;
        public double Remaining {get;private set;}
        public bool Raining {get;private set;}
        public float Hour=>(float)((6+24*seconds/Cycle)%24);
        public LakeClock(int seed){
            rng=new Random(seed);
            Schedule(false);
        }
        public void SetTime(float hour){
            seconds=((hour-6+24)%24)*Cycle/24;
        }
        public void Schedule(bool rain){
            Raining=rain;
            Remaining=rain?60+180*rng.NextDouble():120+360*rng.NextDouble();
        }
        public void Tick(double dt){
            if(dt<=0)return;
            seconds=(seconds+dt)%Cycle;
            while(dt>=Remaining){
                dt-=Remaining;
                Schedule(!Raining);
            }
            Remaining-=dt;
        }
    }
}
