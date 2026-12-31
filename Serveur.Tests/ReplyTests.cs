using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les habitants répondent avec de vraies phrases, et pas toujours la même.</summary>
    public sealed class ReplyTests
    {
        [Test]
        public void EveryTopic_HasWordsForEachMood([Values(1, 0, -1)] int mood)
        {
            foreach (Topic topic in Topic.All)
            {
                bool isTold = topic.Id == Topic.News && mood > 0;
                string narrated = mood > 0 ? topic.Good : mood < 0 ? topic.Bad : topic.Flat;
                if (narrated.Length == 0 || isTold) continue;
                var said = new HashSet<string>();
                for (int turn = -3; turn < 9; turn++) said.Add(Replies.Of(topic, mood, turn));
                Assert.That(said, Has.Count.GreaterThanOrEqualTo(4), topic.Id);
                foreach (string line in said) Assert.That(line.Length, Is.InRange(5, 70), line);
            }
        }
    }
}
