using System;
using System.Linq;
using NUnit.Framework;
using VIPProject.Puzzles;

namespace VIPProject.Tests
{
    public class PuzzleSequenceGeneratorTests
    {
        [Test]
        public void Targets_AreDistinctInItemAndColor()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                PuzzleLayout layout = PuzzleSequenceGenerator.Generate(5, 5, 3, 3, new Random(seed));

                Assert.AreEqual(3, layout.Targets.Count);
                Assert.AreEqual(3, layout.Targets.Select(t => t.Item).Distinct().Count(), $"seed {seed}");
                Assert.AreEqual(3, layout.Targets.Select(t => t.Color).Distinct().Count(), $"seed {seed}");
            }
        }

        [Test]
        public void Decoys_NeverEqualATargetOrEachOther()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                PuzzleLayout layout = PuzzleSequenceGenerator.Generate(5, 5, 3, 4, new Random(seed));

                Assert.AreEqual(4, layout.Decoys.Count);
                foreach (PuzzlePick decoy in layout.Decoys)
                    Assert.IsFalse(layout.Targets.Contains(decoy), $"decoy equals a target, seed {seed}");
                Assert.AreEqual(layout.Decoys.Count, layout.Decoys.Distinct().Count(), $"duplicate decoy, seed {seed}");
            }
        }

        [Test]
        public void Decoys_ShareAnItemOrColorWithATarget()
        {
            PuzzleLayout layout = PuzzleSequenceGenerator.Generate(6, 6, 3, 5, new Random(1));
            foreach (PuzzlePick decoy in layout.Decoys)
            {
                bool near = layout.Targets.Any(t => t.Item == decoy.Item || t.Color == decoy.Color);
                Assert.IsTrue(near);
            }
        }

        [Test]
        public void SameSeed_GivesSameLayout()
        {
            PuzzleLayout a = PuzzleSequenceGenerator.Generate(5, 5, 3, 3, new Random(42));
            PuzzleLayout b = PuzzleSequenceGenerator.Generate(5, 5, 3, 3, new Random(42));

            CollectionAssert.AreEqual(a.Targets.ToList(), b.Targets.ToList());
            CollectionAssert.AreEqual(a.Decoys.ToList(), b.Decoys.ToList());
        }

        [Test]
        public void DifferentSeeds_GiveDifferentOrders()
        {
            var orders = Enumerable.Range(0, 50)
                .Select(seed => string.Join(",", PuzzleSequenceGenerator.Generate(5, 5, 3, 3, new Random(seed)).Targets))
                .Distinct()
                .Count();
            Assert.Greater(orders, 10);
        }

        [Test]
        public void TooFewDecoyCandidates_ClampsInsteadOfThrowing()
        {
            // 3 items x 3 colors = 9 pairs, 3 are targets, so at most 6 decoys exist.
            PuzzleLayout layout = PuzzleSequenceGenerator.Generate(3, 3, 3, 50, new Random(7));
            Assert.AreEqual(6, layout.Decoys.Count);
        }

        [Test]
        public void SixTargets_FromFourItemsAndFiveColors_AreDistinctPairs()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                PuzzleLayout layout = PuzzleSequenceGenerator.Generate(4, 5, 6, 4, new Random(seed));

                Assert.AreEqual(6, layout.Targets.Count);
                Assert.AreEqual(6, layout.Targets.Distinct().Count(), $"seed {seed}");
                foreach (PuzzlePick decoy in layout.Decoys)
                    Assert.IsFalse(layout.Targets.Contains(decoy), $"seed {seed}");
            }
        }

        [Test]
        public void ImpossibleRequests_Throw()
        {
            Assert.Throws<ArgumentException>(() => PuzzleSequenceGenerator.Generate(1, 1, 2, 0, new Random(0)));
            Assert.Throws<ArgumentException>(() => PuzzleSequenceGenerator.Generate(5, 5, 0, 0, new Random(0)));
            Assert.Throws<ArgumentException>(() => PuzzleSequenceGenerator.Generate(0, 5, 1, 0, new Random(0)));
        }

        [Test]
        public void Code_HasRequestedLength_AndIsSeedStable()
        {
            string a = PuzzleSequenceGenerator.GenerateCode(6, new Random(5));
            string b = PuzzleSequenceGenerator.GenerateCode(6, new Random(5));

            Assert.AreEqual(6, a.Length);
            Assert.AreEqual(a, b);
            StringAssert.DoesNotContain("0", a);
            StringAssert.DoesNotContain("O", a);
        }
    }
}
