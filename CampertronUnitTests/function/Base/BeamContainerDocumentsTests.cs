using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronUnitTests.function.Base
{
    // What a person reads about Beam in a container, and record §GO's own evidence, read as files of the repository (`v0.6.1`'s
    // adapters, container metadata, documentation and release Beam smoke test; D188): the guides name the container's port
    // 8791, the published host port and the two things a container's receiver asks, in the product's own words; they keep the
    // port on a trusted network and never forward it from a router; no guide recommends an address of the container; the Docker
    // guide tells the image's user 1654 and Unraid's 99:100 apart, says what the cache folder is for and that a read-only
    // root needs a writable /tmp; nothing claims an Unraid listing, a published `v0.6.1`, a corrected template, a submission
    // or a finished Phase D or E, and nothing of `v0.7.0` is taken up; §GO records PR #238's completion with every identity
    // in full, the adapters, the image, the smoke test and its forty-seven negative controls. Read-only; nothing is run,
    // fetched or written. (The scope lock and the core's headroom: BeamContainerScopeTests.)
    public class BeamContainerDocumentsTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Docker() => Read("docs", "docker.md");
        private static string Go() => PublicationTests.RecordGO();
        private static string Stated() => BeamContainerScopeTests.Stated(Go());

        // the guides and the web example: what a person reads about a container
        private static IEnumerable<(string Name, string Text)> Guides()
        {
            foreach (string Name in new[] { "docker.md", "transfer.md", "web-ui.md", "security.md", "troubleshooting.md", "platforms.md" })
            {
                yield return (Name, Read("docs", Name));
            }
            yield return ("examples/web/compose.yaml", Read("examples", "web", "compose.yaml"));
            yield return ("README.md", Read("README.md"));
        }

        // the documents that say where `v0.6.1` and the Unraid milestone stand
        private static IEnumerable<(string Name, string Text)> State() =>
            BeamContainerScopeTests.Statements().Concat(Guides());

        // a text's section under a third-level heading, to the next heading
        private static string Under(string Text, string Heading)
        {
            Match Found = Regex.Match(Text + "\n## ", @"\n#{2,3} " + Regex.Escape(Heading) + @"\n(.*?)(?=\n#{2,3} )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // ---- the port, the published host port and the two fields ----

        [Test]
        public void TheGuides_NameThePort8791_ThePublishedHostPort_AndTheTwoThingsAContainersReceiverAsks()
        {
            string Port = BeamNetwork.ContainerPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Port, Is.EqualTo("8791"));
            string Guide = Docker(), Beam = Under(Guide, "Beam in a container");
            Assert.That(Guide, Does.Contain("| " + Port + " | a Beam receiver, only while one is on | no: you publish it deliberately |")
                .And.Contain("The image names both ports, which publishes neither. Nothing listens in the default Monitoring mode, and nothing listens on " + Port + " unless you started a receiver."));
            // the mapped host port: published deliberately, the container's own port fixed, another host port possible and typed
            Assert.That(Beam, Does.Contain("Receiving needs a port you publish, because a sender on another computer can't reach the container itself:")
                .And.Contain("Publish the Beam port when you start the container, for example `--publish " + Port + ":" + Port + "` beside the web UI's port. Inside the container a receiver always listens on port " + Port + ".")
                .And.Contain("The number before the colon is the host port, the one a sender uses; you can map another one, for example `--publish 9000:" + Port + "`.")
                .And.Contain("**" + BeamFlowWording.ContainerPortField + ":** " + Port + ", unless you mapped another host port. Then type that one: Campertron can't see the mapping.")
                .And.Contain("**" + BeamFlowWording.ContainerAddressField + ":** the address, on your network, of the computer that runs the container. On Unraid that is the Unraid server's address. It is never an address of the container itself.")
                .And.Contain("When you opened the web UI by that address, Campertron proposes it; otherwise the field is empty and you type it.")
                .And.Contain("Campertron doesn't test the address or the port, and it saves neither: you give them each time you receive."));
            Assert.That(BeamContainerRules.DefaultHostPort, Is.EqualTo(BeamNetwork.ContainerPort), "the field's default is the container's own port");
            // the other guides say the same thing shorter, and point to it
            Assert.That(Read("docs", "transfer.md"), Does.Contain("- **In a container, a receiver is reached only through a port you publish.** There the receiver asks for the address and the host port the sender types (the address of the computer that runs the container, and " + Port + " unless you mapped another host port) and never offers an address of the container itself ([Docker](docker.md#beam-in-a-container))."));
            string Trouble = Read("docs", "troubleshooting.md");
            Assert.That(Trouble, Does.Contain("With a receiver in a container, check that the container publishes its Beam port (" + Port + " inside the container), that the address at the sender is the one of the computer that runs the container, not the container's own, and that the port at the sender is the host port")
                .And.Contain("- In a container, Campertron can't see which host port is mapped to its Beam port and doesn't test the address you give a receiver: a wrong one shows only when the sender can't connect."));
            Assert.That(Read("examples", "web", "compose.yaml"), Does.Contain(Port), "the web example names the Beam port");
            // no guide says that Campertron finds, checks or publishes the mapped port
            const string Finds = @"\bCampertron\b[^.\n]{0,40}\b(finds?|detects?|discovers?|reads?|knows?|sees|checks?|tests?|verif(y|ies)|publishes)\b[^.\n]{0,30}\b(the )?(mapped|host|published|Beam) port\b";
            List<string> Found = BeamContainerScopeTests.Claims(Guides(), Finds);
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            Assert.That(BeamContainerScopeTests.IsClaim("Campertron detects the mapped port.", Finds), Is.True);
            Assert.That(BeamContainerScopeTests.IsClaim("Campertron can't see which host port is mapped.", Finds), Is.False);
        }

        // ---- the trusted network and the router ----

        [Test]
        public void TheGuides_KeepTheBeamPortOnATrustedNetwork_AndNeverForwardItFromARouter()
        {
            Assert.That(Under(Docker(), "Beam in a container"), Does.Contain("Keep the Beam port on your trusted home network, and never forward it from your router. Campertron publishes no port by itself and changes no firewall, router or container.")
                .And.Contain("A reverse proxy in front of the web UI doesn't carry Beam."));
            Assert.That(Read("docs", "security.md"), Does.Contain("- **In a container, a Beam receiver listens on the container's port 8791 on every address of the container,** because only a published port can reach it; outside a container Campertron never listens that way for Beam.")
                .And.Contain("Who can reach it is decided by how you publish that port. Keep it on your trusted home network, and never forward it from your router. Nothing listens on it unless a receiver is on"));
            // the product says the same sentence
            Assert.That(BeamFlowWording.ContainerTrustedNetwork, Is.EqualTo("Keep the Beam port on your trusted home network. Never forward it from your router."));
            // no guide tells a person to forward, open or expose the Beam port to the internet or at a router
            const string Forward = @"\b(forward|open|expose|publish)\b[^.\n]{0,50}\b(Beam|8791)\b[^.\n]{0,50}\b(router|internet|public|WAN|port forwarding)\b|\b(router|internet|public|WAN)\b[^.\n]{0,50}\b(forward|open|expose)\b[^.\n]{0,40}\b(Beam|8791)\b";
            List<string> Found = BeamContainerScopeTests.Claims(Guides(), Forward);
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            Assert.That(BeamContainerScopeTests.IsClaim("To receive from outside, forward the Beam port at your router.", Forward), Is.True);
            Assert.That(BeamContainerScopeTests.IsClaim("Never forward the Beam port from your router.", Forward), Is.False, "a denial is no claim");
        }

        // ---- no address of the container ----

        [Test]
        public void NoGuideRecommendsAnAddressOfTheContainer_AndTheGuideSaysItIsNeverOffered()
        {
            Assert.That(Under(Docker(), "Beam in a container"), Does.Contain("The receiver shows, and copies, only the address and the port you gave it. It never offers an address of the container, such as one that begins with `172.17.`: a sender on another computer can't reach it.")
                .And.Contain("If you type one, Campertron warns you; for an address it can't check, it says so. Either way you decide whether to go on."));
            // every sentence of a guide about Beam that names an address of the container says not to use it, or that it is not
            // offered (a reverse proxy's network in the web UI's guide is not Beam's)
            const string Internal = @"172\.1[6-9]\.|172\.2\d\.|172\.3[01]\.|\b(the )?container's (own |internal |bridge )?(IP )?address\b|\baddress(es)? of the container\b|\bDocker(-| )internal address\b|\bbridge address\b";
            const string Refuses = @"\b(never|not|no|can't|cannot|doesn't|isn't|warns?|unless|instead of)\b";
            const string OfBeam = @"\b(Beam|sender|receiver|receives?|pairing)\b";
            bool Recommends(string Sentence) => Regex.IsMatch(Sentence, Internal, Loose) && Regex.IsMatch(Sentence, OfBeam, Loose) && !Regex.IsMatch(Sentence, Refuses, Loose);
            var Positive = new List<string>();
            foreach ((string Name, string Text) in Guides())
            {
                Positive.AddRange(DocumentationTests.Sentences(Text).Where(Recommends).Select(S => Name + ": " + S));
            }
            Assert.That(Positive, Is.Empty, string.Join("\n", Positive));
            Assert.That(DocumentationTests.Sentences("At the sender, type the container's address, for example 172.17.0.2.").Any(Recommends), Is.True, "a recommendation is seen");
            Assert.That(DocumentationTests.Sentences("The receiver's address is 172.17.0.2 on Docker's default bridge.").Any(Recommends), Is.True, "an address offered as the receiver's is seen");
            Assert.That(DocumentationTests.Sentences("It never offers an address of the container to a sender.").Any(Recommends), Is.False, "a refusal is no recommendation");
            // nor does a guide tell a person to choose Local network or the container's address in a container, as the web UI's
            // former note did
            const string Former = @"\bchoose the container's address\b|\bin a container[^.\n]{0,60}\bchoose (\*\*)?Local network\b";
            Assert.That(Guides().SelectMany(G => Regex.Matches(G.Text, Former, Loose).Select(M => G.Name + ": " + M.Value)), Is.Empty);
            // and the product's own sentences name no such address as one to use
            foreach (string Sentence in new[] { BeamFlowWording.ContainerListens, BeamFlowWording.ContainerSenderConnects, BeamFlowWording.ContainerAddressHelp, BeamFlowWording.ContainerPortHelp })
            {
                Assert.That(Regex.IsMatch(Sentence, @"172\.\d+\.|Docker-internal", Loose), Is.False, Sentence);
            }
            Assert.That(BeamFlowWording.ContainerAddressHelp, Does.Contain("never a name, and not the container's own address"));
        }

        // ---- the two users, the cache folder and a read-only root ----

        [Test]
        public void TheDockerGuide_TellsTheTwoUsersApart_SaysWhatTheCacheFolderIsFor_AndThatAReadOnlyRootNeedsAWritableTmp()
        {
            string Guide = Docker();
            // the image's own user for a container a person starts; 99:100 for the folders Unraid creates; not interchangeable
            Assert.That(Guide, Does.Contain("A container you start yourself runs as user ID 1654 (the image's own user), so make the folders writable for it:")
                .And.Contain("Another user works too, when both folders and everything already in them are writable for it: `--user 99:100`, for example, fits the folders Unraid creates ([Unraid](#unraid)). The two are not interchangeable. Folders written by one user are refused by the other, with one error at the start, until you change their owner."));
            string Unraid = Under(Guide, "Unraid");
            // (until §HF the section said the image's user and Unraid's apart for a container added by hand; since §HF the template
            // runs as 99:100 and the section says so, with 1654's folders refused until their owner changes)
            Assert.That(Unraid, Does.Contain("as Unraid's own `nobody:users` (`--user 99:100` as **Extra Parameters**)")
                .And.Contain("Both folders, and everything already in them, must be writable for user 99 and group 100, which fits the folders Unraid creates under `appdata`. Folders written as the image's own user, 1654, are refused until you change their owner, for example `chown -R 99:100` on Campertron's own `appdata` folder, never on `appdata` itself."));
            // 1654 is never called Unraid's or a template's user
            const string Wrong = @"\b1654\b[^.\n]{0,60}\b(is|as) (Unraid's|the Unraid template's|the template's|`?nobody(:users)?`?)|\b(Unraid's|the Unraid template's|the template's) (own )?user( ID)? (is )?1654\b|\b(Unraid|the template)\b[^.\n]{0,40}\b(runs|starts)\b[^.\n]{0,30}\bas (user( ID)? )?1654\b";
            Assert.That(Guides().SelectMany(G => Regex.Matches(G.Text, Wrong, Loose).Select(M => G.Name + ": " + M.Value)), Is.Empty);
            Assert.That(Regex.IsMatch("The Unraid template's user is 1654.", Wrong, Loose), Is.True);
            Assert.That(Regex.IsMatch("The template runs the container as user ID 1654.", Wrong, Loose), Is.True);
            // the cache folder: every search and every check of the Monitoring, not only a refresh
            Assert.That(Guide, Does.Contain("- `/cache`, the cache: every search and every check of the Monitoring keep what they read about a campground here, and a refresh of the campground data downloads into it and needs about 1.15 GB free while it runs. It is used all the time, not only during a refresh."));
            const string RefreshOnly = @"`?/cache`?[^.\n]{0,80}\b(only|just|solely)\b[^.\n]{0,40}\b(for|by|during|when)\b[^.\n]{0,20}\b(a |the )?refresh|\b(only|just) (a |the )?refresh\b[^.\n]{0,30}\buses? `?/cache`?";
            List<string> Only = BeamContainerScopeTests.Claims(Guides(), RefreshOnly);
            Assert.That(Only, Is.Empty, string.Join("\n", Only));
            Assert.That(BeamContainerScopeTests.IsClaim("`/cache` is used just for a refresh of the campground data.", RefreshOnly), Is.True);
            // a read-only root: /config and /cache writable, and a writable /tmp for the index
            string ReadOnly = Guide.Split('\n').Single(L => L.StartsWith("A read-only root filesystem works only as far as", StringComparison.Ordinal));
            Assert.That(ReadOnly, Does.Contain("`/config` and `/cache` stay writable").And.Contain("Give it a writable `/tmp` too, for example `--tmpfs /tmp`: without one the campground data is prepared without Campertron's index, because the database's temporary files need `/tmp`.")
                .And.Contain("Campertron goes on without the index; nothing is damaged.").And.Contain("Running the container that way is not part of the automated tests."));
            foreach ((string Name, string Text) in Guides())
            {
                foreach (string Sentence in Text.Split('\n').Where(L => Regex.IsMatch(L, @"read-only root|--read-only\b", Loose)))
                {
                    Assert.That(Sentence, Does.Contain("/tmp"), Name + ": a read-only root is never described without the writable /tmp it needs");
                }
            }
        }

        // ---- no listing, publication, corrected template, submission or finished phase ----

        private static readonly (string Claim, string Pattern, string Example)[] FalseStates =
        {
            ("an Unraid listing exists", @"\bCampertron (is|was|has been) (now )?(listed|available|published|in) (in|on|through)? ?(Unraid'?s? )?Community Applications\b|\b(install|find|search for) Campertron (in|from|through) (the )?(Unraid )?(Community Applications|Apps tab)\b|\bthe (Community Applications |Unraid )?(listing|template) (is|was|has been) (live|listed|published|available|accepted)\b",
                "Campertron is listed in Community Applications."),
            ("`v0.6.1` is published", @"`?v?0\.6\.1`? (is|was|has been) (now )?(published|released|tagged|out|available|the latest release|Latest)\b|\b(the )?(tag|release|candidate) `?v0\.6\.1`? (exists|was created|is published)\b|\bGHCR'?s? `?0\.6\.1`?\b[^.\n]{0,20}\b(is|was) (pushed|published|moved)\b",
                "`v0.6.1` is published."),
            ("Phase D or E is complete", @"\bPhases? (D|E|D and E)\b[^.\n;]{0,30}\b(is|are|was|were|has|have) (now )?(complete|completed|passed|done|finished|judged)\b",
                "Phases D and E are complete."),
            ("`campertron-unraid` is corrected", @"`?campertron-unraid`?[^.\n;]{0,40}\b(is|was|has been) (now )?(corrected|updated|changed|fixed|merged with the Beam port)\b|\bthe template (now )?(has|carries|publishes|supports) (a |the |its )?Beam( receive)? port\b|\bthe corrected template (is|was|has been) merged\b",
                "`campertron-unraid` is corrected."),
            ("Community Applications was submitted to", @"\b(Campertron|the template|it) (is|was|has been) submitted\b|\bthe (Community Applications )?submission (is|was|has been) (made|sent|done|open|accepted|approved)\b|\bsubmitted (it |the template |Campertron )?to Community Applications\b",
                "The template was submitted to Community Applications."),
        };

        [Test]
        public void NothingClaimsAnUnraidListing_APublishedV061_ACorrectedTemplate_ASubmission_OrAFinishedPhase()
        {
            // what the guides said instead until §HF; since §HF Campertron is listed, and they say so (UnraidMilestoneCompleteTests)
            Assert.That(Under(Docker(), "Unraid"), Does.StartWith("\nCampertron is in Unraid's Community Applications ("));
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("- On Unraid, install Campertron from Community Applications ([Docker guide](docker.md#unraid))."));
            foreach ((string Claim, string Pattern, string Example) in FalseStates)
            {
                // (since §HF the Unraid milestone is complete: Campertron is listed, its template has the Beam port, the submission
                // was made and Phases D and E passed, record §HF, so those claims are true, and only their patterns are checked)
                if (Claim is "an Unraid listing exists" or "Phase D or E is complete" or "`campertron-unraid` is corrected" or "Community Applications was submitted to")
                {
                    Assert.That(PublicationTests.RecordHF(), Does.Contain("**The listing** [V]").And.Contain("**Phase D** [V]").And.Contain("**G11 and D194** [V]").And.Contain("**The submission** [V]"));
                    Assert.That(BeamContainerScopeTests.IsClaim(Example, Pattern), Is.True, Claim + ": the pattern sees its example");
                    continue;
                }
                // (since §HB `v0.6.1` is published and the documents say so: that claim is true, record §HB, and only its pattern is checked)
                if (Claim == "`v0.6.1` is published")
                {
                    Assert.That(PublicationTests.RecordHB(), Does.Contain("**Release run #247** [V]"));
                    Assert.That(BeamContainerScopeTests.IsClaim(Example, Pattern), Is.True, Claim + ": the pattern sees its example");
                    continue;
                }
                // (the Unraid plan's design says what the template will publish; where the template stands is said elsewhere)
                List<string> Found = BeamContainerScopeTests.Claims(State().Where(T => Claim != "`campertron-unraid` is corrected" || T.Name != "unraid-ca-plan.md"), Pattern);
                Assert.That(Found, Is.Empty, Claim + ":\n" + string.Join("\n", Found));
                Assert.That(BeamContainerScopeTests.IsClaim(Example, Pattern), Is.True, Claim + ": the pattern sees its example");
            }
            Assert.That(BeamContainerScopeTests.IsClaim("Phases D and E restart only after `v0.6.1` is published and verified.", FalseStates[1].Pattern), Is.False, "a condition is no claim");
            Assert.That(BeamContainerScopeTests.IsClaim("`campertron-unraid` is unchanged and has no Beam port.", FalseStates[3].Pattern), Is.False);
            // where `v0.6.1` stands, said plainly in the current state, the plan and the record
            string Current = Read("docs", "ai-context", "current-state.md");
            // (until §GP the sentence ended "Readiness is not claimed."; since it the readiness is assessed, and still nothing is published)
            Assert.That(PublicationTests.MovedGP("Roadmap position: `v0.6.1`, none of it published"), Does.Contain("None of it is published: no candidate exists, `v0.6.0` stays the latest release and keeps the defect, `campertron-unraid` is unchanged and has no Beam port, the private Unraid validation and Phases D and E are pending, and no Community Applications submission occurred. Readiness is not claimed."));
            // (from §GP until §GQ it said that no candidate existed; since §GQ candidate #240 is superseded, and still nothing is published)
            Assert.That(PublicationTests.MovedGQ("Roadmap position: the readiness assessed, none of it published"), Does.Contain("None of it is published: no candidate exists, `v0.6.0` stays the latest release and keeps the defect, `campertron-unraid` is unchanged and has no Beam port, the private Unraid validation and Phases D and E are pending, and no Community Applications submission occurred. D187's \"no product release\" and \"no Beam port\" are superseded.")
                .And.Contain("**Its readiness is assessed** (§GP; `v0.6.1-readiness.md`): ready for a separately approved candidate dispatch, on the evidence of one Linux x64 computer:"));
            // (from §GU until §GV the sentence named `campertron-unraid` and the submission too; since §GV the milestone's own line says them)
            Assert.That(PublicationTests.MovedGV("Roadmap position: candidate #242"), Does.Contain("None of it is published: `v0.6.0` stays the latest release and keeps the defect, `campertron-unraid` is unchanged and has no Beam port, the private Unraid validation and Phases D and E are pending, and no Community Applications submission occurred. D187's \"no product release\" and \"no Beam port\" are superseded."));
            // (from §GU until §HA candidate #242's acceptance and supersession led the line, moved unchanged to §HA; since §HA candidate #245's acceptance)
            Assert.That(PublicationTests.MovedHA("Roadmap position: the candidates"), Does.Contain("**Candidate #242 is accepted with its personal tests' limits (D190, §GT) and superseded for the release** (D191, §GU; `v0.6.1-readiness.md`)"));
            // (from §HA until §HB, which moved those lines when `v0.6.1` was published; since §HB it is published, the template unchanged)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("None of it is published: `v0.6.0` stays the latest release and keeps the defect; the private Unraid validation and Phases D and E are pending. D187's \"no product release\" and \"no Beam port\" are superseded.")
                .And.Contain("**Candidate #245 is accepted** (D193, §HA): validated (§GX), its personal tests reported passed. Candidate #242 is superseded (D191).")
                .And.Contain("- **`v0.6.0`, Latest and immutable:**"));
            // (from §HB until §HF it also said that nothing was submitted and the template had no Beam port, moved unchanged to §HF)
            // (from §HB until §HQ, which moved the section when `v0.7.0` was published; since §HQ `v0.6.1` keeps its identity in one line)
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // (from §HQ until §IJ, which moved the section when `v0.7.1` was published; since §IJ `v0.7.0` keeps its identity in one line)
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("`v0.6.1` is release 479468453 (tag object `6376b3cb…` on `72b4f3d`, body `f924961c…`, §HB)"));
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.Contain("No Community Applications submission occurred; the template still has no Beam port."));
            // (from §GT until §GU it said candidate #242 was accepted; since §GU it is superseded for the release, and still nothing is published)
            Assert.That(PublicationTests.MovedGU("Roadmap position: candidate #242 accepted"), Does.StartWith("  **Candidate #242 is accepted and its personal-test gate closed with its limits** (D190, §GT; `v0.6.1-readiness.md`):"));
            // (from §GS until §GT it said the readiness waited for TD-88's correction; since §GT candidate #242 is accepted, and still nothing is published)
            Assert.That(PublicationTests.MovedGT("Roadmap position: the readiness waits for TD-88"), Does.Contain("**Its readiness waits for TD-88's correction** (§GR, §GS; `v0.6.1-readiness.md`):").And.Contain("Candidate #240 stays superseded (D189, §GQ); a new candidate is required."));
            // (from §GR until §GS it said the readiness was revalidated; since §GS it waits for TD-88's correction, and still nothing is published)
            Assert.That(PublicationTests.MovedGS("Roadmap position: the readiness revalidated"), Does.Contain("**Its readiness is revalidated after D189** (§GR; `v0.6.1-readiness.md`): ready for a separately approved new candidate dispatch, on one Linux x64 computer's evidence. Candidate #240 stays superseded (D189, §GQ); a new candidate is required."));
            // (from §GQ until §GR it said candidate #240 was superseded; since §GR the readiness is revalidated, and still nothing is published)
            Assert.That(PublicationTests.MovedGR("Roadmap position: candidate #240 superseded"), Does.Contain("**Its candidate #240 is superseded** (D189, §GQ): Release dry run #240 on `fcb4e91` passed its automated validation and was accepted;"));
            Assert.That(Stated(), Does.Contain("**Where `v0.6.1` stands** [V]: the library part (§GN) and the adapters, the image's metadata, the guides and the release smoke test (this record) are implemented, the second only once this pull request is merged.")
                .And.Contain("No candidate exists; no workflow was dispatched; nothing of `v0.6.1` is tagged, released or published; `campertron-unraid` is unchanged and has no Beam port; the private Unraid validation and the combined Phases D and E are pending; nothing is submitted to Community Applications. Readiness is not claimed:"));
            // nothing of a later version is taken up
            // (until §HF it stayed next after the milestone, the line moved unchanged to §HF; since §HF the milestone is complete and it is next)
            Assert.That(PublicationTests.MovedHF("Roadmap position: what is next, and what needs its own approval"), Does.Contain("`v0.7.0` stays next after the Unraid milestone completes, and nothing later is pulled forward."));
            // (until §HG it started only with its own approval, the lines moved unchanged to §HG; since §HG each of its pull requests does)
            Assert.That(PublicationTests.MovedHG("Roadmap position: what is next"), Does.Contain("`v0.7.0`, the desktop-managed web interface (D144, D169), is the next release; it starts only with its own approval, and nothing later is pulled forward."));
            Assert.That(PublicationTests.MovedHG("Roadmap position: authorized now, and not authorized"), Does.Contain("`v0.7.0` or later work and an announcement."));
            // (from §HG until §HH PR B and later work stayed closed, the line moved unchanged to §HH; since §HH PR C and later work does)
            Assert.That(PublicationTests.MovedHH("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`'s PR B or later work and an announcement."));
            // (from §HH until §HI PR C and later work stayed closed, the line moved unchanged to §HI; since §HI PR D and later work does)
            Assert.That(PublicationTests.MovedHI("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`'s PR C or later work and an announcement."));
            // (from §HI until §HJ PR D and later work stayed closed, the line moved unchanged to §HJ; since §HJ PR E and later work does)
            Assert.That(PublicationTests.MovedHJ("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`'s PR D or later work and an announcement."));
            // (from §HJ until §HK PR E and later work stayed closed, the line moved unchanged to §HK; since §HK PR F does)
            Assert.That(PublicationTests.MovedHK("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`'s PR E or later work and an announcement."));
            // (from §HK until §HL PR F stayed closed, the line moved unchanged to §HL; since §HL the readiness does)
            Assert.That(PublicationTests.MovedHL("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; each of its pull requests starts only with its own approval, and nothing later is pulled forward.").And.Contain("`v0.7.0`'s PR F and an announcement."));
            // (from §HL until §HM the readiness stayed closed, the lines moved unchanged to §HM; since §HM the candidate stays closed)
            Assert.That(PublicationTests.MovedHM("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; nothing later is pulled forward.").And.Contain("`v0.7.0`'s readiness and an announcement."));
            // (from §HM until §HQ, which moved the lines when `v0.7.0` was published; since §HQ `v0.7.1` stays closed: V070PublicationTests)
            Assert.That(PublicationTests.MovedHQ("Roadmap position: authorized now, not authorized and what is next"), Does.Contain("`v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; nothing later is pulled forward (open question #68).").And.Contain("`v0.7.1`'s audit and an announcement."));
            const string Later = @"`v0\.(7|8|9|10)\.0`[^.\n;]{0,40}\b(is|was|has) (now )?(begun|started|in work|under way|implemented)\b|\b(began|started|begun) (work on )?`v0\.(7|8|9|10)\.0`";
            List<string> Begun = BeamContainerScopeTests.Claims(State(), Later);
            Assert.That(Begun, Is.Empty, string.Join("\n", Begun));
            Assert.That(BeamContainerScopeTests.IsClaim("`v0.7.0` is begun.", Later), Is.True);
            Assert.That(File.Exists(DocumentationTests.Repo(".github", "release-notes", "v0.6.1.md")), Is.True, "until D190 no notes fragment; since it (§GT) the curated fragment, merged with the records");
        }

        // ---- record §GO ----

        [Test]
        public void Go_RecordsPr238sCompletion_WithEveryIdentityInFull_ItsChecksMergeAndCleanup()
        {
            string Record_ = Stated();
            string Part = Record_.Split('\n').SkipWhile(L => !L.StartsWith("**A. PR #238's completion** [V]", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0).Aggregate((A, B) => A + "\n" + B);
            foreach (string Fact in new[]
            {
                "the branch `v0.6.1/beam-container-library`, four commits on `45722502ef045ffce3133226888382ee456a6b70`",
                "`9730461a42e8173755a37c53a8830851e3a8832e`", "`52d22f14ea8150c3a0617a72240426a7690a414b`", "`277f82198067a23a387eea864cf956806cb91fb9`", "`f6f2607272b041814dde00f80b3e4923d94fb115`",
                "CI #553 (48444371619, `pull_request`, 2026-12-10 from 00:58:13 to 01:07:59 UTC) passed in both jobs on the tested merge `140c17e75e68425ddf0aad5ef2047bb0f04ad90d`",
                "`BeamAdvertisedTests` (162 of 162), `BeamContainerAddressTests` (112 of 112) and `BeamContainerBindingTests` (9 of 9) natively and skipped `BeamContainerNamespaceTests`' eight",
                "The automatic Release dry run #237 (48444371821, `pull_request`, from 00:58:14 to 01:13:47 UTC) passed, its publication jobs skipped.",
                "merged on 2026-12-10 at 01:14:49 UTC as `8de768f885cb402b02548fc8ec1b2684288b7ccb`, a merge commit with the parents `45722502ef045ffce3133226888382ee456a6b70` and `f6f2607272b041814dde00f80b3e4923d94fb115` and the tree `edb4d681b9873ca2d5103bdd70d8574fc4852da8`, the head's own.",
                "The post-merge CI #554 (48446757563, `push`, from 01:14:52 to 01:26:32 UTC) passed in both jobs.",
                "Nothing was dispatched or rerun.", "deleted locally and remotely, the remote-tracking references pruned, the stash kept",
            })
            {
                Assert.That(Part, Does.Contain(Fact), Fact);
            }
            // §GN owed it, and the current state gives the short identities
            Assert.That(PublicationTests.RecordGN(), Does.Contain("to the next record (§GO)"));
            Assert.That(PublicationTests.MovedHB("§Changes on `master` since `v0.6.0`"), Does.Contain("PR #238 (`f6f2607`, merged as `8de768f`); §GN."), "as the current state gave it until §HB");
            Assert.That(PublicationTests.MovedGQ("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #238's in §GO; PR #239's in §GP; PR #240's is owed to the next record."), "as the current state said it until §GQ");
            Assert.That(PublicationTests.MovedGP("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #238's in §GO; PR #239's is owed to the next record."), "as the current state said it until §GP");
            Assert.That(Record_, Does.Contain("what happened to this pull request afterwards is owed to the next record (§GP)")
                .And.Contain("**Owed** (each with its own approval where it needs one): this pull request's checks, merge, post-merge check and cleanup, to the next record (§GP);"));
            // the history index has the record
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §GO, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-10 UTC at its end"));
        }

        [Test]
        public void Go_RecordsTheAdapters_TheImage_TheSmokeTest_ItsLimits_AndFortySevenNegativeControlsEachSeen()
        {
            string Record_ = Stated();
            foreach (string Fact in new[]
            {
                // the approval and its boundary
                "\"Implement and merge the Campertron v0.6.1 adapters, container metadata, documentation, and Beam release-smoke PR.\"",
                "\"This PR must complete the Campertron-side user-visible implementation but must not publish v0.6.1 and must not modify campertron-unraid.\"",
                // one detector, three hosts
                "**The container's word, by host** [V]: one detector, `Load.InContainer()`, and only hosts read it.",
                "`InteractiveSession.BeamFor`: `new BeamApplication(InContainer: Load.InContainer())`", "The desktop card's is made with `InContainer: false`, a fixed value.",
                "`DOTNET_RUNNING_IN_CONTAINER` is named nowhere in Beam or its adapters, and there is no second detector, setting, variable or option.",
                // the web UI: the form, the candidate, the warnings, the port
                "no \"This computer only\", no \"Local network\", no radio, no list, no address or interface of the container, no wildcard, no bound endpoint.",
                "The page takes `Request.Host` as those checks and the forwarded-headers step left it (a forwarded Host only for a trusted proxy; the page reads no header)",
                "Nothing is resolved or probed, a refused candidate is not shown, the library has no ASP.NET Core dependency, and the Host is never a bind address.",
                "a first start with the box already sent is not enough, and another address drops the warning.",
                "It changes nothing of the bind: the receiver listens inside the container on 8791 whatever is typed. Nothing probes the mapping, and neither field is saved.",
                // the console and the desktop
                "No scope question, no address list, no address of the container.", "No setting, environment variable, command-line option, menu change or terminal framework;",
                "No view, control, field, layout or word changed",
                // the image and the smoke test
                "the Dockerfile gained one instruction, `EXPOSE 8791`, with its comment, after `EXPOSE 8790`.", "`c3d66986b2ef6f99d4ec45a7ed9efd27eba0c6707a550be96fc8ff42d1255f7e`",
                "No option leaves it out, and **no workflow file changed**:", "`--publish 127.0.0.1::8790 --publish 127.0.0.1::8791`, each binding checked to be on 127.0.0.1 only;",
                "no TCP connection opened and no UDP datagram sent (`/proc/net/snmp`, `snmp6`), so no name was looked up and nothing left it;",
                "It pulls, builds and pushes nothing, needs no Unraid and no second computer, and weakens no earlier check:",
                // the documents, and what is left for the publication
                "`../../v0.4.0-beam.md` is corrected without rewriting it:", "**Left for the publication** [V]: the README", "Neither was changed. No notes fragment was written:",
                // no new decision
                "**What was decided inside D188** [I]: no new decision.",
            })
            {
                Assert.That(Record_, Does.Contain(Fact), Fact);
            }
            // the limits: what did not run
            string Limits = Record_.Split('\n').Single(L => L.StartsWith("**Limits of this evidence** [V]:", StringComparison.Ordinal));
            foreach (string Limit in new[] { "Linux x64 only.", "a container receiving from another computer;", "the `linux/arm64` image's receive (a release run's);", "the IPv6 wildcard in a real container", "Unraid.", "An advertised address is never verified, by design." })
            {
                Assert.That(Limits, Does.Contain(Limit), Limit);
            }
            // the forty-seven negative controls, AC01 to AC47 in order, each with its defect, its checks and what saw it
            var Rows = Regex.Matches(Go(), @"(?m)^\| (AC\d\d) \| ([^|\n]+) \| ([^|\n]+) \| (\d+) \|$").ToList();
            Assert.That(Rows.Select(R => R.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 47).Select(N => "AC" + N.ToString("00"))), "AC01 to AC47, in order, once each");
            foreach (Match Row in Rows)
            {
                Assert.That(int.Parse(Row.Groups[4].Value), Is.GreaterThanOrEqualTo(1), Row.Groups[1].Value + " was seen by at least one failing test or case");
                Assert.That(Row.Groups[2].Value.Trim().Length, Is.GreaterThan(20), Row.Groups[1].Value + " names its defect");
            }
            Assert.That(Record_, Does.Contain("each a deliberate defect applied alone to the working tree, the named checks run, and the file put back from the bytes read before it (`git diff` equal before and after); none was committed.")
                .And.Contain("A control that could bind a wildcard ran only in the isolated network namespace."));
            // the rules name the controls where they keep the behavior
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("negative controls AC01 to AC47 of record §GO"));
            // nothing unfilled is left in the record
            Assert.That(Regex.Matches(Go(), @"@@[A-Z]+@@|<!--").Select(M => M.Value), Is.Empty, "no placeholder is left");
        }
    }
}
