using CampertronLibrary.function.RecDotOrg.data;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.data
{
    // v0.5.0's PR 4 (SA-10): a run's campsite details (CampsiteDetailSet) and a search's copies of them
    // (SearchCampsiteDetails), by themselves: a file is read once for the run however many searches ask and however
    // they ask at once, the equipment and the attributes each only when asked for, and what a search is given is its own.
    // The campground is SearchScale's small one, in a temporary folder of the class's own.
    public class CampsiteDetailSetTests
    {
        private static readonly ScaleCampground Small = SearchScale.Small;
        private string CachePath = string.Empty;

        [OneTimeSetUp]
        public void WriteTheCache()
        {
            CachePath = Path.Join(Path.GetTempPath(), "CampertronDetailTests-" + Guid.NewGuid().ToString("N"));
            SearchScale.WriteCache(CachePath, Small);
        }

        [OneTimeTearDown]
        public void RemoveTheCache()
        {
            if (Directory.Exists(CachePath))
            {
                Directory.Delete(CachePath, true);
            }
        }

        private static AvailabilityData Candidate(int Index) => new AvailabilityData { CampsiteID = SearchScale.SiteId(Small, Index), CampsiteName = SearchScale.SiteName(Index) };

        private static List<string> Texts(int Index) => SearchScale.Attributes(Index).Select(Pair => Pair.AttributeName + ":" + Pair.AttributeValue).ToList();

        [Test]
        public void TheEquipmentAndTheAttributes_AreEachReadOnlyWhenAskedFor_AndOnceForTheRun()
        {
            var Run = new CampsiteDetailSet();
            using var Reads = new CacheReads(CachePath);

            SearchCampsiteDetails First = Run.ForSearch(CachePath);
            List<string> Equipment = First.Equipment(Candidate(2));
            ReadCounts AfterTheEquipment = Reads.Snapshot();
            AttributeValueLists Attributes = First.Attributes(Candidate(2));
            for (int Again = 0; Again < 50; Again++)
            {
                SearchCampsiteDetails Next = Run.ForSearch(CachePath);
                Next.Equipment(Candidate(2));
                Next.Attributes(Candidate(2));
                First.Equipment(Candidate(2));
                First.Attributes(Candidate(2));
            }
            ReadCounts All = Reads.Snapshot();

            Assert.Multiple(() =>
            {
                Assert.That(Equipment, Is.EqualTo(SearchScale.Equipment(2)));
                Assert.That(Attributes.AttValuePair!.Select(Pair => (Pair.AttributeName, Pair.AttributeValue)), Is.EqualTo(SearchScale.Attributes(2).Select(Pair => (Pair.AttributeName, Pair.AttributeValue))));
                Assert.That(Attributes.AttValuePairStr, Is.EqualTo(Texts(2)));
                Assert.That(AfterTheEquipment.Paths, Is.EqualTo(new[] { Path.Join(CachePath, SearchScale.SiteId(Small, 2) + "-Equipment.json") }), "the equipment alone: the attributes were not asked for yet");
                Assert.That((All.Equipment, All.Attributes, All.Paths.Count), Is.EqualTo((1, 1, 2)), "each file once for the run's 51 searches");
                Assert.That(Run.Count, Is.EqualTo(1), "one campsite was read");
            });
        }

        [Test]
        public void SearchesThatAskAtOnce_ReadEachFileOnce_AndEachGetsItsOwnCopy()
        {
            var Run = new CampsiteDetailSet();
            var Given = new System.Collections.Concurrent.ConcurrentBag<(int Index, List<string> Equipment, AttributeValueLists Attributes)>();
            using var Reads = new CacheReads(CachePath);
            using var Together = new Barrier(16);

            Task[] Searches = Enumerable.Range(0, 16).Select(Number => Task.Factory.StartNew(() =>
            {
                SearchCampsiteDetails Mine = Run.ForSearch(CachePath);
                Together.SignalAndWait(TimeSpan.FromSeconds(60));
                for (int Index = 0; Index < Small.Sites; Index++)
                {
                    int Site = (Index + Number) % Small.Sites;
                    Given.Add((Site, Mine.Equipment(Candidate(Site)), Mine.Attributes(Candidate(Site))));
                }
            }, TaskCreationOptions.LongRunning)).ToArray();
            Assert.That(Task.WaitAll(Searches, TimeSpan.FromSeconds(120)), Is.True, "the searches returned");
            ReadCounts All = Reads.Snapshot();

            Assert.Multiple(() =>
            {
                Assert.That((All.Equipment, All.Attributes, All.MostReadsOfOneFile), Is.EqualTo((Small.Sites, Small.Sites, 1)), "each campsite's two files once, whoever asked first");
                Assert.That(Given, Has.Count.EqualTo(16 * Small.Sites));
                Assert.That(Given.All(G => G.Equipment.SequenceEqual(SearchScale.Equipment(G.Index)) && G.Attributes.AttValuePairStr!.SequenceEqual(Texts(G.Index))), Is.True, "every search was given the campsite's own values");
                Assert.That(Given.Select(G => (object)G.Equipment).Concat(Given.Select(G => (object)G.Attributes)).Concat(Given.Select(G => (object)G.Attributes.AttValuePair!))
                    .Concat(Given.Select(G => (object)G.Attributes.AttValuePairStr!)).Concat(Given.SelectMany(G => G.Attributes.AttValuePair!.Cast<object>()))
                    .Distinct(ReferenceEqualityComparer.Instance).Count(), Is.EqualTo(16 * Small.Sites * (4 + SearchScale.AttributesPerSite)), "no list and no attribute is shared between two searches");
            });
        }

        [Test]
        public void ASearchsCandidatesOfOneCampsite_CarryTheSearchsOneCopy_AndACandidateKeepsWhatItCarries()
        {
            var Run = new CampsiteDetailSet();
            SearchCampsiteDetails Mine = Run.ForSearch(CachePath);
            AvailabilityData One = Candidate(4);
            AvailabilityData Other = Candidate(4);
            var Carried = new List<string> { "Carried" };
            AvailabilityData Carrying = new AvailabilityData { CampsiteID = SearchScale.SiteId(Small, 4), PermittedEquipmentList = Carried };

            Mine.Equipment(One);
            Mine.Attributes(One);
            Mine.Equipment(Other);
            Mine.Attributes(Other);

            Assert.Multiple(() =>
            {
                Assert.That(One.PermittedEquipmentList, Is.Not.Null.And.SameAs(Other.PermittedEquipmentList), "one copy of a campsite's equipment for the search's nights of it");
                Assert.That(One.CampsiteAttributeLists, Is.Not.Null.And.SameAs(Other.CampsiteAttributeLists));
                Assert.That(Mine.Equipment(Carrying), Is.SameAs(Carried), "a candidate that carries its equipment keeps it");
                Assert.That(Run.ForSearch(CachePath).Equipment(Candidate(4)), Is.Not.SameAs(One.PermittedEquipmentList).And.EqualTo(One.PermittedEquipmentList), "another search's copy is another list");
            });
        }

        // what a search changes in what it was given stays its own: the run's later searches get the file's values
        [Test]
        public void WhatASearchChangesInItsCopy_IsNotGivenToTheNextSearch()
        {
            var Run = new CampsiteDetailSet();
            AvailabilityData Mine = Candidate(1);
            SearchCampsiteDetails First = Run.ForSearch(CachePath);
            First.Equipment(Mine).Add("SPOILED");
            First.Attributes(Mine).AttValuePair!.ForEach(Pair => Pair.AttributeValue = "SPOILED");
            First.Attributes(Mine).AttValuePairStr!.Clear();

            AvailabilityData Theirs = Candidate(1);
            SearchCampsiteDetails Second = Run.ForSearch(CachePath);

            Assert.Multiple(() =>
            {
                Assert.That(Second.Equipment(Theirs), Is.EqualTo(SearchScale.Equipment(1)));
                Assert.That(Second.Attributes(Theirs).AttValuePair!.Select(Pair => Pair.AttributeValue), Is.EqualTo(SearchScale.Attributes(1).Select(Pair => Pair.AttributeValue)));
                Assert.That(Second.Attributes(Theirs).AttValuePairStr, Is.EqualTo(Texts(1)));
            });
        }
    }
}
