using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class SecurityTeamTests
    {
        sealed class Member : ISecurityMember
        {
            public bool Available { get; set; }=true;
        }

        [Test]
        public void AReplacementMustHaveAnIndependentReportAndStartFromZero()
        {
            var team=new SecurityTeam();
            var first=new Member();
            var second=new Member();
            team.Register(first);
            team.Register(second);
            team.Request(first,Crime.Robbery,Vector3.left);
            team.Request(second,Crime.Killing,Vector3.right);
            Assert.AreSame(second,team.Caller);
            Assert.False(team.Advance(3,Crime.None));
            second.Available=false;
            Assert.False(team.Advance(.2f,Crime.None));
            Assert.AreSame(first,team.Caller);
            Assert.AreEqual(Crime.Robbery,team.Pending);
            Assert.AreEqual(Vector3.left,team.Incident);
            Assert.Less(team.Call.RingProgress,.1f);
            second.Available=true;
            first.Available=false;
            Assert.False(team.Advance(5,Crime.None));
            Assert.IsNull(team.Caller);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(5)]
        [TestCase(10)]
        public void LocalSearchAndRadioStaySeparate(int size)
        {
            for(int seed=0;seed<100;seed++)
            {
                var random=new System.Random(seed);
                var team=new SecurityTeam();
                var members=new Member[size];
                for(int i=0;i<size;i++) team.Register(members[i]=new Member());
                int first=random.Next(size);
                var incident=new Vector3(seed,0,-1);
                team.Request(members[first],Crime.Robbery,incident);
                for(int i=0;i<size;i++) team.Request(members[i],Crime.Robbery,Vector3.zero);
                Assert.AreSame(members[first],team.Caller);
                Assert.False(team.Advance(.1f+2.8f*(float)random.NextDouble(),Crime.None));
                team.Sight(Vector3.forward);
                Assert.AreEqual(incident,team.Incident);
                Assert.AreEqual(Vector3.forward,team.LastSeen);
                int response=0,exits=0,protect=0;
                foreach(var member in members)
                    switch(team.Assignment(member))
                    {
                        case SecurityTeam.Post.Respond: response++; break;
                        case SecurityTeam.Post.Exit: exits++; break;
                        case SecurityTeam.Post.Protect: protect++; break;
                    }
                Assert.AreEqual(Mathf.Min(2,(size+1)/2),response);
                Assert.AreEqual(Mathf.Min(2,size/2),exits);
                Assert.AreEqual(Mathf.Max(0,size-4),protect);
                members[first].Available=false;
                Assert.False(team.Advance(.05f,Crime.None));
                if(size==1) Assert.IsNull(team.Caller);
                else
                {
                    Assert.True(team.Caller.Available);
                    Assert.False(team.Advance(2.95f,Crime.None));
                    Assert.True(team.Advance(.15f,Crime.None));
                    Assert.AreEqual(Vector3.zero,team.Incident,"The second guard reports their own observation");
                }
                team.Cancel();
                team.Age(6.1f);
                Assert.False(team.Searching);
                foreach(var member in members) Assert.AreEqual(SecurityTeam.Post.Patrol,team.Assignment(member));
            }
        }
    }
}
