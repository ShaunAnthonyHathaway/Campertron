using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.4.0's publication and the documents after it (D169, record §FM): the README names the published release with its
    // stable links and the published image; nothing a user reads claims a signature, a notarization or a person's test on macOS;
    // MX18b's deleted and reconstructed evidence stays internal history; the roadmap after v0.4.0 is D169's, in order, with the
    // public announcement given no version; the current state, the release index, the release history and the record give one
    // published identity; the site stays version-free and its update separately gated.
    // Since v0.5.0's publication (record §FY) the same for v0.5.0: the README names it with its immutable links, the current
    // state, the index, the history and §FY give its identity (17 assets, Latest, immutable, GHCR's index and manifests), v0.4.0
    // stays as published and is no longer Latest, the site still names v0.4.0 and its update waits for its own approval,
    // nothing is announced; since §GC v0.6.0's PR 3 (D182) is the one thing authorized, after PR 2 (§GB) and PR 1 (§GA); the list of the
    // changes since v0.4.0 is read where it moved, in §FY.
    // Since v0.6.0's publication (record §GG) the same for v0.6.0, published by Release run #236 at its attempt 2, the
    // maintainer's approved rerun of its one failed job: the current state, the index, the history and §GG give its identity,
    // v0.5.0 stays as published and is no longer Latest, the README and the site still name v0.5.0 and their updates wait for
    // their own approvals, nothing is announced; the text of the current state the publication's records replaced is read where
    // it moved, in §GG.
    // Since the README's publication-time edits (record §GH, PR #234) the README names the published v0.6.0 with its immutable
    // release page and its image's tag, the screenshot ss18 is recaptured with v0.6.0's words while the site keeps the former
    // copy, the site's update is owed with its own approval, the Unraid milestone is not begun and nothing is announced; the
    // text of the current state those edits replaced is read where it moved, in §GH.
    // Since the README's publication-time edits for v0.6.1 (record §HC, G10's README part) the same for the published v0.6.1:
    // its release page and its image's tag, while the site keeps v0.6.0 and its former copies until its own update.
    // Read-only on the repository; nothing is run, fetched or written.
    public class PublicationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";

        // the published identity, as the hosted state gave it after Release run #236's attempt 2 (record §GG)
        private const string TagObject = "977474d17a5f20369d145517d90e351f92ff966f";
        private const string Commit = "6384b218df6708f349a3fbeb58f7e8acf59684bf";
        private const string Tree = "477e8c68d062d8f23c0a0b8fc26c7d90f9695a85";
        private const string ReleaseId = "474459389";
        private const string RunId = "48177454681";
        private const string Body = "ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb";
        private const string Image = "sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58";
        // its platform manifests and the two attestation manifests of its index (§GG)
        private static readonly string[] Manifests =
        {
            "sha256:b2fe33009c22dc675e9a2a29439595bbeccc0a309426a33b10f74ab4230204fc", "sha256:0fc70d45547459998a01ebd45d7e99a723c99e2824dc0fded305b6ecb28fd420",
            "sha256:c0aa014f24fd533067f83b5829572b0a5e0ca7a3cd7acfd049df39d803c1cd5d", "sha256:fd0e6b713c1aae0abfcefb6e7041a9713c1cfffbaa7a9a44735db5b2a702b528",
        };

        // v0.5.0's, as the hosted state gave it after Release run #225 (record §FY): published, immutable, no longer Latest
        private const string TagObject050 = "9bad1e75dda1418681f51726eecd5993272d8d80";
        private const string Commit050 = "59459130ccaba12d5a2fa706d8ed4b12224b85d2";
        private const string Tree050 = "c060740f87354b61c21061546b02450be0a0fca5";
        private const string ReleaseId050 = "471572897";
        private const string RunId050 = "47705752767";
        private const string Body050 = "7f4797646a83da376c1a3739be9c2983c77a2a506bda15c989486bc682d04f90";
        private const string Image050 = "sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab";
        // its platform manifests and the two attestation manifests of its index (§FY)
        private static readonly string[] Manifests050 =
        {
            "sha256:5e952234d1f2412be2149d7847be01042e4fcaa5ed65fa2321c5ed75a6d7963e", "sha256:fc0dd142b1a7e9b6ef2d09b4a81aaab1c126eab6b037b83fe39756ddfccadc4c",
            "sha256:ded9c8d02fd9a2c95f55b78547688b53462639c5b78ce4c96fb8e8c3c8ef392c", "sha256:7f6f1aa606cb5f6fb30e1a632a950c3c2a6b1c4c349130410d8130e26b8594a1",
        };

        // v0.4.0's, as the hosted state gave it after Release run #210 (record §FM): published, immutable, no longer Latest
        private const string TagObject040 = "e10f7a4ab0bfd51e704573657265748923567d48";
        private const string Commit040 = "5b501fefc2034246df3c53c0d1c34416a358330f";
        private const string Tree040 = "a945701cc865eec35c7de2540d62d6c700a06519";
        private const string ReleaseId040 = "470360623";
        private const string RunId040 = "47525616394";
        private const string Body040 = "50dd7cdc17809bbb69ff8f650a6b5e451c5c88b70c83a43012791b7be6625000";
        private const string Image040 = "sha256:265561475fba9bf6e3dd93a8e0ac29a75e52f3a3f718e8c5cfd5b813e356a397";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");

        // the text of a second-level section of a document, without its heading
        private static string Section(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // a lettered record: from its heading to the next record's, or to the end of its file
        internal static string Record(string File_, string Label)
        {
            string Records = Read("docs", "ai-context", "history", "validation", File_);
            Match Found = Regex.Match(Records, @"\n### " + Label + @"\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the record §" + Label + " exists");
            return Found.Groups[1].Value;
        }

        // the records of the three publications: v0.6.0's (§GG), v0.5.0's (§FY) and v0.4.0's (§FM)
        private static string Record() => Record("gc_v0.6.0.md", "GG");
        private static string RecordGH() => Record("gc_v0.6.0.md", "GH");
        // since §GI the records are in a new file, gi_v0.6.0.md (gc_v0.6.0.md neared its size recommendation with §GH): PR #234's
        // completion (§GI) and the site's update for v0.6.0 (§GJ)
        private static string RecordGI() => Record("gi_v0.6.0.md", "GI");
        private static string RecordGJ() => Record("gi_v0.6.0.md", "GJ");
        // PR #235's completion with its Pages deployment (§GK), and the Unraid Community Applications milestone's read-only audit
        // and scope lock (§GL, D187)
        internal static string RecordGK() => Record("gi_v0.6.0.md", "GK");
        internal static string RecordGL() => Record("gi_v0.6.0.md", "GL");
        internal static string RecordGM() => Record("gi_v0.6.0.md", "GM");
        internal static string RecordGN() => Record("gi_v0.6.0.md", "GN");
        // v0.6.1's adapters, container metadata, documentation and release Beam smoke test, with the text it moved out of the core
        internal static string RecordGO() => Record("gi_v0.6.0.md", "GO");
        // since §GP the records are in a new file, gp_v0.6.1.md (gi_v0.6.0.md neared its size recommendation with §GO): v0.6.1's
        // readiness, with PR #239's completion and the text it moved out of the core
        internal static string RecordGP() => Record("gp_v0.6.1.md", "GP");
        // v0.6.1's Send settings by Beam correction (D189), with PR #240's completion, candidate #240 and the text it moved out
        // of the core
        internal static string RecordGQ() => Record("gp_v0.6.1.md", "GQ");
        // v0.6.1's readiness revalidated after D189, with PR #241's completion, the README's table of interfaces and the text it
        // moved out of the core
        internal static string RecordGR() => Record("gp_v0.6.1.md", "GR");
        internal static string RecordGS() => Record("gp_v0.6.1.md", "GS");
        internal static string RecordGT() => Record("gp_v0.6.1.md", "GT");
        // since §GU the records are in a new file, gu_v0.6.1.md (gp_v0.6.1.md neared its size recommendation with §GT): the
        // interactive console's one current screen (D191), with PR #244's completion and the text it moved out of the core
        internal static string RecordGU() => Record("gu_v0.6.1.md", "GU");
        // the desktop GUI's and the web UI's words (D192), with PR #245's completion, the notes' Unraid sentence and the text
        // it moved out of the core
        internal static string RecordGV() => Record("gu_v0.6.1.md", "GV");
        // TD-89's correction: a killed browser's NetLog cut in its end, with PR #246's completion, Release dry run #244 and the text
        // it moved out of the core
        internal static string RecordGW() => Record("gu_v0.6.1.md", "GW");
        // v0.6.1's candidate #245: PR #247's completion, TD-89 resolved, the one dispatch, its automated validation, its builds and
        // the text it moved out of the core
        internal static string RecordGX() => Record("gu_v0.6.1.md", "GX");
        // TD-90's correction: PR #248's completion, its post-merge CI #576, the investigation, the correction, its controls and the
        // text it moved out of the core
        internal static string RecordGY() => Record("gu_v0.6.1.md", "GY");
        // TD-90 resolved: PR #249's completion, its post-merge CI #578, the readiness and the text it moved out of the core
        internal static string RecordGZ() => Record("gu_v0.6.1.md", "GZ");
        internal static string RecordHA() => Record("gu_v0.6.1.md", "HA");
        // since §HB the records are in a new file, hb_v0.6.1.md (gu_v0.6.1.md neared its size recommendation with §HA): PR #251's
        // completion, and v0.6.1's pre-tag dry run #246, tag, publication and the records after it
        internal static string RecordHB() => Record("hb_v0.6.1.md", "HB");
        // PR #252's completion, and v0.6.1's README publication-time edits (G10's README part) with four screenshots recaptured
        internal static string RecordHC() => Record("hb_v0.6.1.md", "HC");
        // PR #253's completion, and the site's update for the published v0.6.1 (G10's site part) with three screenshots copied
        internal static string RecordHD() => Record("hb_v0.6.1.md", "HD");
        internal static string RecordHE() => Record("hb_v0.6.1.md", "HE");
        // the Unraid Community Applications milestone's completion, with PR #255's (§HF; D194)
        internal static string RecordHF() => Record("hb_v0.6.1.md", "HF");
        // PR #256's completion, and v0.7.0's decisions and plan (§HG; D195; PR A)
        internal static string RecordHG() => Record("hb_v0.6.1.md", "HG");
        // PR #257's completion, and v0.7.0's PR B, the reusable hosted web infrastructure (§HH; D196, ER-54)
        internal static string RecordHH() => Record("hb_v0.6.1.md", "HH");
        // PR #258's completion, and v0.7.0's PR C, the desktop GUI's web interface (§HI; D197, ER-54 amended): the first record of
        // hi_v0.7.0.md
        internal static string RecordHI() => Record("hi_v0.7.0.md", "HI");
        // PR #259's completion, and v0.7.0's PR D, the local network's choice (§HJ; D198, ER-54 amended)
        internal static string RecordHJ() => Record("hi_v0.7.0.md", "HJ");
        // PR #260's completion, and v0.7.0's PR E, the native validation and the packaging checks (§HK; D199, ER-28 and ER-54 amended)
        internal static string RecordHK() => Record("hi_v0.7.0.md", "HK");
        internal static string RecordHL() => Record("hi_v0.7.0.md", "HL");
        internal static string RecordHM() => Record("hi_v0.7.0.md", "HM");
        internal static string RecordHN() => Record("hi_v0.7.0.md", "HN");
        // PR #264's completion, and v0.7.0's curated notes (§HO; D201, G6)
        internal static string RecordHO() => Record("hi_v0.7.0.md", "HO");
        internal static string RecordHP() => Record("hi_v0.7.0.md", "HP");
        // PR #266's completion, and v0.7.0's pre-tag dry run #254, tag, publication and the records after it (§HQ): the first record of
        // hq_v0.7.0.md
        internal static string RecordHQ() => Record("hq_v0.7.0.md", "HQ");
        // PR #267's completion, its failed post-merge CI #616 and the correction of a GUI test (§HR, TD-93)
        internal static string RecordHR() => Record("hq_v0.7.0.md", "HR");
        // PR #268's completion, and the README's publication-time edits for v0.7.0 (§HS, G10's README part)
        internal static string RecordHS() => Record("hq_v0.7.0.md", "HS");
        // PR #269's completion, and the site's update for v0.7.0 (§HT, G10's site part)
        internal static string RecordHT() => Record("hq_v0.7.0.md", "HT");
        // PR #270's completion with its Pages deployment, and v0.7.1's decisions and plan (§HU, D202, PR 1)
        internal static string RecordHU() => Record("hq_v0.7.0.md", "HU");
        // PR #271's completion and v0.7.1's PR 2, the shared notification infrastructure (§HV)
        internal static string RecordHV() => Record("hq_v0.7.0.md", "HV");
        private static string Record050() => Record("fv_v0.5.0.md", "FY");
        private static string Record040() => Record("fk_v0.4.0.md", "FM");

        // a version's entry in the release history (the entries before it are older records, not this change's)
        private static string ReleaseEntry(string Version, string Published)
        {
            string History = Read("docs", "ai-context", "history", "releases.md");
            Match Entry = Regex.Match(History, @"\n\*\*`v" + Regex.Escape(Version) + "`, published " + Regex.Escape(Published) + @" UTC\*\*[^\n]*\n(.*?)(?=\n\*\*`v|$)", RegexOptions.Singleline);
            Assert.That(Entry.Success, Is.True, "the release history has v" + Version + "'s entry");
            return Entry.Groups[1].Value;
        }

        private static string ReleaseEntry() => ReleaseEntry("0.6.0", "2026-12-08 23:17:55");
        private static string ReleaseEntry050() => ReleaseEntry("0.5.0", "2026-12-06 22:00:04");
        private static string ReleaseEntry040() => ReleaseEntry("0.4.0", "2026-12-05 13:48:58");

        // a block of current-state.md that a publication's record moved, unquoted (each of its lines quoted "  > ", a blank one
        // "  >"), by the start of its bold title: §GG's (v0.6.0's) by Moved, §FY's (v0.5.0's) by Moved050
        private static string Moved(string Record_, string Label, string Title)
        {
            Match Block = Regex.Match(Record_, @"\n- \*\*" + Regex.Escape(Title) + @"[^\n]*\n((?:  >[^\n]*(?:\n|$))+)");
            Assert.That(Block.Success, Is.True, Label + " holds the moved block " + Title);
            return string.Join("\n", Block.Groups[1].Value.TrimEnd('\n').Split('\n').Select(L => L == "  >" ? string.Empty : L.Substring(4)));
        }

        internal static string Moved(string Title) => Moved(Record(), "§GG", Title);
        internal static string Moved050(string Title) => Moved(Record050(), "§FY", Title);
        internal static string MovedGH(string Title) => Moved(RecordGH(), "§GH", Title);
        internal static string MovedGJ(string Title) => Moved(RecordGJ(), "§GJ", Title);
        internal static string MovedGL(string Title) => Moved(RecordGL(), "§GL", Title);
        internal static string MovedGM(string Title) => Moved(RecordGM(), "§GM", Title);
        internal static string MovedGN(string Title) => Moved(RecordGN(), "§GN", Title);
        internal static string MovedGO(string Title) => Moved(RecordGO(), "§GO", Title);
        internal static string MovedGP(string Title) => Moved(RecordGP(), "§GP", Title);
        internal static string MovedGQ(string Title) => Moved(RecordGQ(), "§GQ", Title);
        internal static string MovedGR(string Title) => Moved(RecordGR(), "§GR", Title);
        internal static string MovedGS(string Title) => Moved(RecordGS(), "§GS", Title);
        internal static string MovedGT(string Title) => Moved(RecordGT(), "§GT", Title);
        internal static string MovedGU(string Title) => Moved(RecordGU(), "§GU", Title);
        internal static string MovedGV(string Title) => Moved(RecordGV(), "§GV", Title);
        internal static string MovedGW(string Title) => Moved(RecordGW(), "§GW", Title);
        internal static string MovedGX(string Title) => Moved(RecordGX(), "§GX", Title);
        internal static string MovedGY(string Title) => Moved(RecordGY(), "§GY", Title);
        internal static string MovedGZ(string Title) => Moved(RecordGZ(), "§GZ", Title);
        internal static string MovedHA(string Title) => Moved(RecordHA(), "§HA", Title);
        internal static string MovedHB(string Title) => Moved(RecordHB(), "§HB", Title);
        internal static string MovedHC(string Title) => Moved(RecordHC(), "§HC", Title);
        internal static string MovedHD(string Title) => Moved(RecordHD(), "§HD", Title);
        internal static string MovedHE(string Title) => Moved(RecordHE(), "§HE", Title);
        internal static string MovedHF(string Title) => Moved(RecordHF(), "§HF", Title);
        internal static string MovedHG(string Title) => Moved(RecordHG(), "§HG", Title);
        internal static string MovedHH(string Title) => Moved(RecordHH(), "§HH", Title);
        internal static string MovedHI(string Title) => Moved(RecordHI(), "§HI", Title);
        internal static string MovedHJ(string Title) => Moved(RecordHJ(), "§HJ", Title);
        internal static string MovedHK(string Title) => Moved(RecordHK(), "§HK", Title);
        internal static string MovedHL(string Title) => Moved(RecordHL(), "§HL", Title);
        internal static string MovedHM(string Title) => Moved(RecordHM(), "§HM", Title);
        internal static string MovedHN(string Title) => Moved(RecordHN(), "§HN", Title);
        internal static string MovedHO(string Title) => Moved(RecordHO(), "§HO", Title);
        internal static string MovedHP(string Title) => Moved(RecordHP(), "§HP", Title);
        internal static string MovedHQ(string Title) => Moved(RecordHQ(), "§HQ", Title);
        internal static string MovedHR(string Title) => Moved(RecordHR(), "§HR", Title);
        internal static string MovedHS(string Title) => Moved(RecordHS(), "§HS", Title);
        internal static string MovedHT(string Title) => Moved(RecordHT(), "§HT", Title);
        internal static string MovedHU(string Title) => Moved(RecordHU(), "§HU", Title);
        internal static string MovedHV(string Title) => Moved(RecordHV(), "§HV", Title);

        // PR #272's completion, its failed post-merge CI #626 and a web test's correction (§HW, TD-95)
        internal static string RecordHW() => Record("hq_v0.7.0.md", "HW");
        internal static string MovedHW(string Title) => Moved(RecordHW(), "§HW", Title);

        // PR #273's completion and TD-94's correction, one time limit for a notification's whole request (§HX)
        internal static string RecordHX() => Record("hq_v0.7.0.md", "HX");
        internal static string MovedHX(string Title) => Moved(RecordHX(), "§HX", Title);

        // PR #274's completion and v0.7.1's PR 3, Pushover in the shared library (§HY)
        internal static string RecordHY() => Record("hq_v0.7.0.md", "HY");
        internal static string MovedHY(string Title) => Moved(RecordHY(), "§HY", Title);

        // PR #275's completion and v0.7.1's PR 4, Pushover, Output Notifications and email's switch in the interfaces (§HZ)
        internal static string RecordHZ() => Record("hq_v0.7.0.md", "HZ");
        internal static string MovedHZ(string Title) => Moved(RecordHZ(), "§HZ", Title);

        // PR #276's completion and v0.7.1's PR 5, the notification settings in Export, Import and Beam (§IA, the first of its file)
        internal static string RecordIA() => Record("ia_v0.7.1.md", "IA");
        internal static string MovedIA(string Title) => Moved(RecordIA(), "§IA", Title);

        // PR #277's completion and v0.7.1's PR 6, the user documentation (§IB)
        internal static string RecordIB() => Record("ia_v0.7.1.md", "IB");
        internal static string MovedIB(string Title) => Moved(RecordIB(), "§IB", Title);

        // PR #278's completion and TD-97's correction (§IC)
        internal static string RecordIC() => Record("ia_v0.7.1.md", "IC");
        internal static string MovedIC(string Title) => Moved(RecordIC(), "§IC", Title);

        // PR #279's completion and the release-readiness corrections' first pull request (§ID)
        internal static string RecordID() => Record("ia_v0.7.1.md", "ID");
        internal static string MovedID(string Title) => Moved(RecordID(), "§ID", Title);

        // PR #280's completion and the release-readiness corrections' second pull request, the Windows CI job's selection (§IE)
        internal static string RecordIE() => Record("ia_v0.7.1.md", "IE");
        internal static string MovedIE(string Title) => Moved(RecordIE(), "§IE", Title);

        // PR #281's completion and the release-readiness corrections' third pull request, the readiness documents and the notes (§IF)
        internal static string RecordIF() => Record("ia_v0.7.1.md", "IF");
        internal static string MovedIF(string Title) => Moved(RecordIF(), "§IF", Title);

        // PR #282's completion, v0.7.1's candidate #272 and its acceptance (D207), and YamlDotNet 18.1.2 for CVE-2026-142212, which supersedes it (D208; §IG)
        internal static string RecordIG() => Record("ia_v0.7.1.md", "IG");
        internal static string MovedIG(string Title) => Moved(RecordIG(), "§IG", Title);

        // PR #283's completion and v0.7.1's candidate #274, its validation, the maintainer's tests and its acceptance (D209; §IH, the first of
        // its file, ih_v0.7.1.md, since ia_v0.7.1.md passed its size recommendation with §IG)
        internal static string RecordIH() => Record("ih_v0.7.1.md", "IH");
        internal static string MovedIH(string Title) => Moved(RecordIH(), "§IH", Title);
        internal static string RecordII() => Record("ih_v0.7.1.md", "II");
        internal static string MovedII(string Title) => Moved(RecordII(), "§II", Title);
        // PR #285's completion and v0.7.1's publication: the pre-tag dry run #275, the tag and Release run #276 at its attempt 6, verified (§IJ)
        internal static string RecordIJ() => Record("ih_v0.7.1.md", "IJ");
        internal static string MovedIJ(string Title) => Moved(RecordIJ(), "§IJ", Title);
        // PR #286's completion and the README's publication-time edits for v0.7.1 (§IK, G10's README part)
        internal static string RecordIK() => Record("ih_v0.7.1.md", "IK");
        internal static string MovedIK(string Title) => Moved(RecordIK(), "§IK", Title);
        // PR #287's completion and the site's update for the published v0.7.1 (§IL, G10's site part)
        internal static string RecordIL() => Record("ih_v0.7.1.md", "IL");
        internal static string MovedIL(string Title) => Moved(RecordIL(), "§IL", Title);
        // PR #288's completion, the site's deployment for the published v0.7.1 checked live, and v0.7.1's closeout (§IM, G10 done)
        internal static string RecordIM() => Record("ih_v0.7.1.md", "IM");
        internal static string MovedIM(string Title) => Moved(RecordIM(), "§IM", Title);
        // PR #289's completion and v0.7.2's decisions and plan, OpenClaw and a generic webhook (D211; §IN, the first of its file)
        internal static string RecordIN() => Record("in_v0.7.2.md", "IN");
        internal static string MovedIN(string Title) => Moved(RecordIN(), "§IN", Title);
        internal static string RecordIO() => Record("in_v0.7.2.md", "IO");
        internal static string MovedIO(string Title) => Moved(RecordIO(), "§IO", Title);
        internal static string RecordIP() => Record("in_v0.7.2.md", "IP");
        internal static string MovedIP(string Title) => Moved(RecordIP(), "§IP", Title);
        internal static string RecordIQ() => Record("in_v0.7.2.md", "IQ");
        internal static string MovedIQ(string Title) => Moved(RecordIQ(), "§IQ", Title);
        internal static string RecordIR() => Record("in_v0.7.2.md", "IR");
        internal static string MovedIR(string Title) => Moved(RecordIR(), "§IR", Title);
        internal static string RecordIS() => Record("in_v0.7.2.md", "IS");
        internal static string MovedIS(string Title) => Moved(RecordIS(), "§IS", Title);
        internal static string RecordIT() => Record("in_v0.7.2.md", "IT");
        internal static string MovedIT(string Title) => Moved(RecordIT(), "§IT", Title);
        internal static string RecordIU() => Record("in_v0.7.2.md", "IU");
        internal static string MovedIU(string Title) => Moved(RecordIU(), "§IU", Title);
        internal static string RecordIV() => Record("in_v0.7.2.md", "IV");
        internal static string MovedIV(string Title) => Moved(RecordIV(), "§IV", Title);

        // the current state's places §IJ rewrote at v0.7.1's publication, as they stood until it (fourteen blocks of current-state.md)
        internal static string StateUntilIJ()
        {
            MatchCollection Blocks = Regex.Matches(RecordIJ(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(14), "§IJ moved fourteen blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedIJ(B.Groups[1].Value)));
        }

        // §Changes on `master` since `v0.7.0` as it stood until §IJ, which moved it whole, its heading with it, at v0.7.1's publication
        internal static string ChangesSinceV070UntilIJ() => Section("\n" + MovedIJ("§Changes on `master` since `v0.7.0`, whole"), "Changes on `master` since `v0.7.0`");

        // §Changes on `master` since `v0.6.0` as it stood until §HB, which moved it whole, its heading with it, at v0.6.1's publication
        internal static string ChangesSinceV060UntilHB() => Section("\n" + MovedHB("§Changes on `master` since `v0.6.0`"), "Changes on `master` since `v0.6.0`");

        // current-state.md as §HB found it, in the parts it moved: its thirteen blocks joined, each unquoted, for an assertion
        // about the text current-state.md held until v0.6.1's publication (the router's six rows are MovedHB's alone)
        internal static string StateUntilHB()
        {
            MatchCollection Blocks = Regex.Matches(RecordHB(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(13), "§HB moved thirteen blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHB(B.Groups[1].Value)));
        }

        // current-state.md as §HH found it, in the parts it moved: its six blocks joined, each unquoted. Since §HH each place it
        // rewrote says "Former text: §HH" alone, and the line it replaced, with the records it named, is here
        internal static string StateUntilHH()
        {
            MatchCollection Blocks = Regex.Matches(RecordHH(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(6), "§HH moved six blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHH(B.Groups[1].Value)));
        }

        // the current state's places §HI rewrote, as they stood until it (seven blocks of current-state.md)
        internal static string StateUntilHI()
        {
            MatchCollection Blocks = Regex.Matches(RecordHI(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(7), "§HI moved seven blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHI(B.Groups[1].Value)));
        }

        // the current state's places §HJ rewrote, as they stood until it (eight blocks of current-state.md)
        internal static string StateUntilHJ()
        {
            MatchCollection Blocks = Regex.Matches(RecordHJ(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(8), "§HJ moved eight blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHJ(B.Groups[1].Value)));
        }

        // the current state's places §HK rewrote, as they stood until it (seven blocks of current-state.md)
        internal static string StateUntilHK()
        {
            MatchCollection Blocks = Regex.Matches(RecordHK(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(7), "§HK moved seven blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHK(B.Groups[1].Value)));
        }

        // the current state's places §HL rewrote, as they stood until it (six blocks of current-state.md)
        internal static string StateUntilHL()
        {
            MatchCollection Blocks = Regex.Matches(RecordHL(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(6), "§HL moved six blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHL(B.Groups[1].Value)));
        }
        internal static string StateUntilHM()
        {
            MatchCollection Blocks = Regex.Matches(RecordHM(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(7), "§HM moved seven blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHM(B.Groups[1].Value)));
        }

        // the current state's places §HN rewrote, as they stood until it (six blocks of current-state.md)
        internal static string StateUntilHN()
        {
            MatchCollection Blocks = Regex.Matches(RecordHN(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(6), "§HN moved six blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHN(B.Groups[1].Value)));
        }

        // the current state's places §HO rewrote, as they stood until it (six blocks of current-state.md)
        internal static string StateUntilHO()
        {
            MatchCollection Blocks = Regex.Matches(RecordHO(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(6), "§HO moved six blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHO(B.Groups[1].Value)));
        }

        // the current state's places §HQ rewrote at v0.7.0's publication, as they stood until it (twelve blocks of current-state.md)
        internal static string StateUntilHQ()
        {
            MatchCollection Blocks = Regex.Matches(RecordHQ(), @"\n- \*\*([^\n]*?); `\.\./\.\./current-state\.md`\*\*[^\n]*\n");
            Assert.That(Blocks.Count, Is.EqualTo(12), "§HQ moved twelve blocks of current-state.md");
            return string.Join("\n", Blocks.Select(B => MovedHQ(B.Groups[1].Value)));
        }

        // §Changes on `master` since `v0.6.1` as it stood until §HQ, which moved it whole, its heading with it, at v0.7.0's publication
        internal static string ChangesSinceV061UntilHQ() => Section("\n" + MovedHQ("§Changes on `master` since `v0.6.1`, whole"), "Changes on `master` since `v0.6.1`");

        // v0.5.0's open-risk line as it was spelled out until §GO: since §GO the section keeps a shorter one, and §GO keeps the
        // line it replaced
        internal static string V050RiskLine()
        {
            string Short = Section(Read("docs", "ai-context", "current-state.md"), "Open risks").Split('\n').Single(L => L.StartsWith("- **`v0.5.0`'s changes (D171 to D179; §FP to §FX):**", StringComparison.Ordinal));
            // (since §HJ a shorter line still: the one §GO left, which named its full text in §GO, is in §HJ)
            Assert.That(Short, Does.Contain("no supported size stated and no timing promised").And.Contain("no person ran candidate #223's checklist (D179)")
                .And.Contain("TD-50, #15 and TD-54 open").And.EndWith("The full text: §HJ."));
            Assert.That(MovedHJ("Open risks: `v0.5.0`'s changes"), Does.Contain("campsites the campground data lacks are counted and said, not shown (TD-50, #15 open)").And.EndWith("The full text: §GO; former text: §GC, §GG, then §GO."));
            string Full = MovedGO("Open risks: `v0.5.0`'s changes");
            Assert.That(Full, Does.StartWith("- **`v0.5.0`'s changes (D171 to D179; §FP to §FX):**").And.Not.Contain("\n"));
            return Full;
        }

        // §Roadmap boundaries with its completed items as they were spelled out until §GO: since §GO the section names them in
        // one short line, and §GO keeps the line it replaced
        internal static string BoundariesInFull()
        {
            string Boundaries = Section(Read("docs", "ai-context", "current-state.md"), "Roadmap boundaries");
            // (since §HU its first line names D202 too; the line as it was until then is in §HU)
            string Ordered = Boundaries.TrimStart('\n').Split('\n')[0];
            Assert.That(Ordered, Does.StartWith("- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0`, D184 (2026-12-08) places the Unraid milestone and D202 (2026-12-16) reconciles it after `v0.7.0`;"));
            Boundaries = Boundaries.Replace(Ordered, MovedHU("Roadmap boundaries: the order"));
            // (since §HB it names v0.6.1 too, since §HQ v0.7.0 and since §IJ v0.7.1; the line as it was from §GO until §HB is in §HB, from §HB
            // until §HQ in §HQ, from §HQ until §IJ in §IJ)
            string Short = "  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.7.1` (D79, D114, D76, D169, D180, D188, D195, D202), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG, §HB, §HQ, §IJ). Former text: §GH, §GO, §HB, §HQ, then §IJ.";
            Assert.That(Boundaries.Split('\n'), Has.Exactly(1).EqualTo(Short), "the completed items are one short line");
            Assert.That(MovedIJ("Roadmap boundaries: done"), Is.EqualTo("  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.7.0` (D79, D114, D76, D169, D180, D188, D195), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG, §HB, §HQ). Former text: §GH, §GO, §HB, then §HQ."), "from §HQ until §IJ");
            Assert.That(MovedHQ("Roadmap boundaries: done"), Is.EqualTo("  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.6.1` (D79, D114, D76, D169, D180, D188), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG, §HB). Former text: §GH, §GO, then §HB."), "from §HB until §HQ");
            Assert.That(MovedHB("Roadmap boundaries: done"), Is.EqualTo("  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.6.0` (D79, D114, D76, D169, D180), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG). Former text: §GH, then §GO."), "until §HB");
            // (since §HF the Unraid milestone is complete; its line and `v0.6.1`'s as they were until §HF are in §HF)
            string[] Lines = Boundaries.Split('\n');
            string Milestone = Lines.Single(L => L.StartsWith("  The Unraid Community Applications milestone (D184", StringComparison.Ordinal));
            string Patch = Lines.Single(L => L.StartsWith("  `v0.6.1` container-aware Beam (D188", StringComparison.Ordinal));
            Assert.That(Milestone, Does.Contain("it is **COMPLETE** since 2026-12-13 (§HF): Campertron is listed."), "since §HF");
            return Boundaries.Replace(Short, MovedGO("Roadmap boundaries: done")).Replace(Milestone + "\n" + Patch, MovedHF("Roadmap boundaries: the Unraid milestone and `v0.6.1`"));
        }

        // every block a record moved is the text it says, with the bytes (its last line break counted), the hash and the number of
        // lines it gives; returns how many blocks it verified
        internal static int VerifiedMovedBlocks(string Record_)
        {
            int Blocks = 0;
            foreach (Match Block in Regex.Matches(Record_, @"(?<=\n)- \*\*[^\n]*\*\* \(lines? (\d+)(?: to (\d+))?; ([\d,]+) bytes, SHA-256 `([0-9a-f]{64})`\):\n((?:  >[^\n]*(?:\n|$))+)"))
            {
                string Text = string.Join("\n", Block.Groups[5].Value.TrimEnd('\n').Split('\n').Select(L => L == "  >" ? string.Empty : L.Substring(4))) + "\n";
                byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Text);
                string First = Block.Groups[1].Value, Last = Block.Groups[2].Success ? Block.Groups[2].Value : First;
                Assert.That(Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(Block.Groups[3].Value), "line " + First + ": its bytes");
                Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes)), Is.EqualTo(Block.Groups[4].Value), "line " + First + ": its hash");
                Assert.That(Text.TrimEnd('\n').Split('\n').Length, Is.EqualTo(int.Parse(Last) - int.Parse(First) + 1), "line " + First + ": its lines");
                Blocks++;
            }
            return Blocks;
        }

        // the list of the changes between v0.4.0 and v0.5.0, as current-state.md kept it until v0.5.0's publication (§FY), and
        // the list of those between v0.5.0 and v0.6.0, as it kept it until v0.6.0's (§GG)
        internal static string ChangesSince040() => Moved050("§Changes on `master` since `v0.4.0`: its list");
        internal static string ChangesSince050() => Moved("§Changes on `master` since `v0.5.0`: its list");

        // what a user reads: the README, the guides, the examples (every text file) and the published notes' fragments (since
        // §FY v0.5.0's is published too, since §GG v0.6.0's, since §HB v0.6.1's, read here since §HC)
        private static List<(string Name, string Text)> UserTexts()
        {
            string Root = DocumentationTests.RepositoryRoot();
            var Files = new List<string> { DocumentationTests.Repo("README.md"), DocumentationTests.Repo(".github", "release-notes", "v0.4.0.md"),
                DocumentationTests.Repo(".github", "release-notes", "v0.5.0.md"), DocumentationTests.Repo(".github", "release-notes", "v0.6.0.md"),
                DocumentationTests.Repo(".github", "release-notes", "v0.6.1.md") };
            Files.AddRange(Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md", SearchOption.TopDirectoryOnly));
            Files.AddRange(Directory.GetFiles(DocumentationTests.Repo("examples"), "*", SearchOption.AllDirectories).Where(F => !F.EndsWith(".png", StringComparison.Ordinal)));
            return Files.OrderBy(F => F, StringComparer.Ordinal)
                .Select(F => (Path.GetRelativePath(Root, F).Replace('\\', '/'), File.ReadAllText(F).Replace("\r\n", "\n"))).ToList();
        }

        // the site's text files, as they are on master (its deployment is separately approved, D87, D170)
        private static List<(string Name, string Text)> SiteTexts()
        {
            string Root = DocumentationTests.RepositoryRoot();
            string[] Kinds = { ".html", ".css", ".js", ".md", ".txt", ".xml", ".json", ".svg", ".webmanifest" };
            return Directory.GetFiles(DocumentationTests.Repo("site"), "*", SearchOption.AllDirectories)
                .Where(F => Kinds.Contains(Path.GetExtension(F)) || Path.GetFileName(F) == "CNAME").OrderBy(F => F, StringComparer.Ordinal)
                .Select(F => (Path.GetRelativePath(Root, F).Replace('\\', '/'), File.ReadAllText(F))).ToList();
        }

        private static List<string> Matches(IEnumerable<(string Name, string Text)> Texts, string Pattern, RegexOptions Options = Loose) =>
            Texts.SelectMany(T => Regex.Matches(T.Text, Pattern, Options).Select(M => T.Name + ": " + M.Value)).ToList();

        // ---- the README and the guides ----

        // (since §IK, the README's publication-time edits for v0.7.1, it names the published 0.7.1, with its stable links, and no
        // earlier or later version; from §HS to §IK it named the published 0.7.0, from §HC to §HS 0.6.1, from §GH to §HC 0.6.0, from §FY to §GH 0.5.0)
        [Test]
        public void TheReadme_NamesThePublishedReleaseAsCurrent_WithStableLinks()
        {
            string Readme = Read("README.md");
            Assert.That(Readme, Does.Contain("**Current release:** [Campertron 0.7.1](" + Repository + "/releases/tag/v0.7.1), the [latest release](" + Repository + "/releases/latest)."),
                "the current release, by its tag's immutable release page, beside the latest release");
            Assert.That(Readme, Does.Not.Contain("[Campertron 0.7.1](" + Repository + "/releases/latest)"), "the version's own link is never the moving latest release");
            Assert.That(Regex.Matches(Readme, @"\[latest release\]\(" + Regex.Escape(Repository) + @"/releases/latest\)").Count, Is.EqualTo(2),
                "the general link to the latest release is kept: the note's and the download step's");
            // the note of the time before the publication is gone, and no earlier version is named as current or as the latest
            // (from §IB until §IK the README said once more that it described the main branch, as 0.7.1; its publication-time edits removed it)
            Assert.That(Regex.Matches(Readme, @"being prepared as|describes the main branch|Until 0\.(6\.[01]|7\.[01]) is released|\bis 0\.[45]\.0\b|/(blob|tree)/v0\.(?:[0-5]\.\d|6\.[01]|7\.0)|releases/tag/v0\.(?:[0-5]\.\d|6\.[01]|7\.0)|(?<![\d.])v?0\.(?:[0-5]\.\d|6\.[01]|7\.0)\b(?!\.\d)", Loose)
                .Select(M => M.Value), Is.Empty, "the README names no earlier version");
            Assert.That(Regex.IsMatch("the latest release is 0.5.0", @"(?<![\d.])v?0\.(?:[0-5]\.\d|6\.[01]|7\.0)\b(?!\.\d)"), Is.True);
            Assert.That(new[] { "the latest release is 0.6.0", "the latest release is 0.6.1", "the latest release is 0.7.0" }.All(S => Regex.IsMatch(S, @"(?<![\d.])v?0\.(?:[0-5]\.\d|6\.[01]|7\.0)\b(?!\.\d)")), Is.True, "since §HC 0.6.0 is an earlier version too, since §HS 0.6.1, since §IK 0.7.0");
            Assert.That(Regex.IsMatch("ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web", @"(?<![\d.])v?0\.(?:[0-5]\.\d|6\.[01]|7\.0)\b(?!\.\d)"), Is.False, "the published 0.7.1 is no earlier version");
            Assert.That(Regex.IsMatch("http://127.0.0.1:8790", @"(?<![\d.])v?0\.(?:[0-5]\.\d|6\.[01]|7\.0)\b(?!\.\d)"), Is.False, "an address is no version");
            // the README gives no upgrade or rollback guidance and no announcement (the release notes and the site are what change)
            string Guidance = @"\bupgrad\w*|\broll(ing|ed)? ?back\b|\bdowngrad\w*|\bannounc\w*|\bnow available\b|\bintroducing\b|\bwe('re| are) (excited|pleased|happy)\b";
            Assert.That(Regex.Matches(Readme, Guidance, Loose).Select(M => M.Value), Is.Empty, "no upgrade, rollback or announcement wording");
            Assert.That(Regex.IsMatch("To roll back, install 0.4.0 again.", Guidance, Loose), Is.True);
            // every link to a release is a stable one: the latest release or the published version's own page, never an asset's
            // download address, a workflow run, an artifact or a dry run's version
            List<string> Unstable = Matches(UserTexts(), @"releases/download/|/actions/runs/|/artifacts/\d|0\.0\.0-dryrun|\bdryrun\b");
            Assert.That(Unstable, Is.Empty, string.Join("\n", Unstable));
            List<string> Releases = Matches(UserTexts(), Regex.Escape(Repository) + @"/releases[^)\s`""]*");
            Assert.That(Releases.Select(R => R.Substring(R.IndexOf(": ", StringComparison.Ordinal) + 2)).Distinct(),
                Is.SubsetOf(new[] { Repository + "/releases/latest", Repository + "/releases/tag/v0.7.1" }), string.Join("\n", Releases));
            // the versioned link is the immutable tag's page: the latest release's address stands only where the latest is meant
            Assert.That(Regex.Matches(Readme, Regex.Escape(Repository) + @"/releases/latest\)").Count, Is.EqualTo(Regex.Matches(Readme, @"\[latest release\]\(").Count),
                "every link to the latest release says so");
        }

        [Test]
        public void TheContainerReferences_AreThePublishedPackage_WithThePublishedTagOrThePlaceholder()
        {
            List<string> References = Matches(UserTexts(), @"ghcr\.io/[^\s`""')]+");
            Assert.That(References, Is.Not.Empty);
            // (since §IK the published 0.7.1's tag; from §HS to §IK 0.7.0's, from §HC to §HS 0.6.1's, from §GH to §HC 0.6.0's)
            List<string> Other = References.Where(R => !Regex.IsMatch(R, @": ghcr\.io/shaunanthonyhathaway/campertronconsole(:(0\.7\.1|<version>))?$")).ToList();
            Assert.That(Other, Is.Empty, "only the supported package, with the published version or the placeholder:\n" + string.Join("\n", Other));
            Assert.That(Read("README.md"), Does.Contain("ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web"), "the README's command uses the published tag");
            // (the two example versions stay 0.6.1, a published version too: §HS's scope was the README alone, and §IK's)
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`"));
            Assert.That(Read("examples", "notifications", "README.md"), Does.Contain("- `<version>` in `compose.yaml`: the image's version, such as `0.6.1`."));
        }

        // claims of a signature, a notarization or a person's test on macOS; a sentence that denies one is no claim
        internal static readonly (string Claim, string Pattern)[] Unearned =
        {
            ("a program is signed", @"\b(is|are|was|were|been) (code-)?signed\b|\bsigned (by|with) (a|an|the|our)\b|\bAuthenticode\b"),
            ("a program is notarized", @"\bnotari[sz]ed\b"),
            ("a person tested on macOS", @"\bmacOS\b[^.]*\b(tested|tried|checked|used) (by (a person|hand|the maintainer|us)|personally|in person)\b|\b(personally|by hand|in person)\b[^.]*\bmacOS\b|\bmacOS\b[^.]*\bpersonal(ly)? test"),
        };

        [Test]
        public void NothingAUserReads_ClaimsASignatureANotarizationOrAPersonsMacOSTest()
        {
            var Found = new List<string>();
            foreach ((string Name, string Text) in UserTexts().Concat(SiteTexts()))
            {
                foreach ((string Claim, string Pattern) in Unearned)
                {
                    Found.AddRange(DocumentationTests.Claims(Text, Pattern).Select(S => Name + ": " + Claim + ": " + S));
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the limitation itself is said
            Assert.That(Read("README.md"), Does.Contain("aren't code-signed").And.Contain("aren't notarized"));
            // the checks see each claim when it is made
            (string Sentence, int Claim)[] Tampered = { ("The programs are code-signed.", 0), ("The macOS programs are notarized.", 1), ("Beam was tested by hand on macOS.", 2) };
            foreach ((string Sentence, int Claim) in Tampered)
            {
                Assert.That(DocumentationTests.Claims(Sentence, Unearned[Claim].Pattern), Is.Not.Empty, "seen: " + Sentence);
            }
        }

        private const string InternalEvidenceHistory = @"\bMX\d{2}[a-z]?\b|\bdeleted in error\b|\breconstruct\w*|\braw evidence\b|\bevidence (was|were) (deleted|lost|removed)\b";

        [Test]
        public void TheInternalEvidenceHistory_StaysOutOfWhatUsersRead()
        {
            List<string> Found = Matches(UserTexts().Concat(SiteTexts()), InternalEvidenceHistory);
            Found.AddRange(Matches(new[] { ("docs/ai-context/v0.4.0-documentation.md §Website", Section(Read("docs", "ai-context", "v0.4.0-documentation.md"), "Website")) }, InternalEvidenceHistory));
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the internal record keeps the accurate disclosure
            Assert.That(Read("docs", "ai-context", "history", "validation", "fk_v0.4.0.md"), Does.Contain("MX18b"));
            Assert.That(Regex.IsMatch("MX18b's raw evidence was deleted in error.", InternalEvidenceHistory, Loose), Is.True);
        }

        // ---- the roadmap after v0.4.0 (D169) ----

        private static readonly string[] Roadmap =
        {
            // since D184 the Unraid Community Applications milestone follows v0.6.0 (until then v0.9.0)
            "`v0.5.0` Search Correctness and Efficiency", "`v0.6.0` Parity Sync", "The Unraid Community Applications milestone", "`v0.7.0` Desktop-managed Web interface",
            "`v0.8.0` Installer and distribution foundations", "`v0.9.0` Operational resilience",
            "`v0.10.0` Stabilization and formal 1.0 readiness", "`v1.0.0` the stable milestone",
        };

        [Test]
        public void TheRoadmapAfter0_4_0_IsD169s_InOrder_WithTheAnnouncementUnassigned()
        {
            // since §GO the completed items are one short line in the section; their line as it was is in §GO
            string Boundaries = BoundariesInFull();
            int Last = -1;
            foreach (string Item in Roadmap)
            {
                int At = Boundaries.IndexOf(Item, Last + 1, StringComparison.Ordinal);
                Assert.That(At, Is.GreaterThan(Last), Item + " follows the item before it");
                Last = At;
            }
            Assert.That(Boundaries, Does.Contain("`v0.4.0` application parity and settings mobility").And.Contain("**PUBLISHED**"));
            // since §FY v0.5.0 is published too, and v0.6.0 is a plan only
            Assert.That(DocumentationTests.Sentences(Boundaries).Single(S => S.Contains("`v0.5.0` Search Correctness and Efficiency", StringComparison.Ordinal)),
                Does.Contain("**PUBLISHED** on 2026-12-06, immutable and verified (§FY)").And.Not.Contain("in work"));
            // since §GG v0.6.0 is published too (since §GH the completed items are one line, their former text in §GH)
            Assert.That(DocumentationTests.Sentences(Boundaries).Single(S => S.Contains("`v0.6.0` Parity Sync (D169, D180)", StringComparison.Ordinal)),
                Does.Contain("**PUBLISHED** on 2026-12-08, immutable and verified (§GG)").And.Not.Contain("in work"));
            // the versions the earlier roadmap gave these items are not kept beside the new ones
            Assert.That(Regex.Matches(Boundaries, @"`v0\.6\.0` other notification providers|`v0\.7\.0` installers|`v0\.8\.0` operational resilience|`v0\.9\.0` stabilization|`v0\.6` line")
                .Select(M => M.Value), Is.Empty);
            // nothing dropped silently: the public announcement has no version, and from D169 until D202 (§HU) the providers the
            // earlier v0.6.0 held had none either, in the line §HU moved; each in its own sentence (a later sentence on the same line is
            // not its). Since D202 no other provider is planned, and the section says so: V071PlanTests
            string Former = MovedHU("Roadmap boundaries: the announcement, after `v1.0.0` and the other notification providers");
            Assert.That(Boundaries, Does.Contain("  No other notification provider is planned (D202): none unless users request it or the maintainer explicitly approves it."));
            foreach ((string Subject, string In) in new[] { ("other notification providers", Former), ("public announcement", Boundaries), ("public announcement", Former) })
            {
                List<string> Said = DocumentationTests.Sentences(In).Where(S => S.Contains(Subject, StringComparison.OrdinalIgnoreCase)).ToList();
                Assert.That(Said.Any(S => Regex.IsMatch(S, @"\bno version assigned\b", Loose)), Is.True, Subject + ": its own sentence says it has no version:\n" + string.Join("\n", Said));
            }
            Assert.That(DocumentationTests.Sentences("Other notification providers (Gotify): `v0.6.0`. Later, with no version assigned: HTTPS.")
                .Where(S => S.Contains("other notification providers", StringComparison.OrdinalIgnoreCase)).Any(S => Regex.IsMatch(S, @"\bno version assigned\b", Loose)), Is.False, "a later sentence is not the providers'");
            // and the announcement is v1.0.0's by no sentence
            string Announced = @"\bannouncement\b[^.]*\b(at|in|with|for) `?v1\.0\.0\b|`?v1\.0\.0`?[^.]*\b(with|and|includes?) the (public )?announcement\b";
            foreach ((string Name, string Text) in new[] { ("current-state.md §Roadmap boundaries", Boundaries), ("roadmap-plans.md", Read("docs", "ai-context", "roadmap-plans.md")) })
            {
                Assert.That(DocumentationTests.Claims(Text, Announced), Is.Empty, Name + " gives the announcement to v1.0.0");
            }
            Assert.That(DocumentationTests.Claims("The public announcement is at `v1.0.0`.", Announced), Is.Not.Empty);
            // the plans' file holds the two new versions' scopes
            string Plans = Read("docs", "ai-context", "roadmap-plans.md");
            foreach (string Heading in new[] { "## `v0.6.0` Parity Sync", "## `v0.7.0` Desktop-managed Web interface", "## `v0.8.0` installer design: the update-check preference" })
            {
                Assert.That(Plans, Does.Contain("\n" + Heading + "\n"), Heading);
            }
            Assert.That(Section(Plans, "`v0.7.0` Desktop-managed Web interface"), Does.Contain("`--web`"), "the explicit web start is kept");
        }

        // ---- the published identity, in every record ----

        [Test]
        public void ThePublishedIdentity_IsTheSameInTheCurrentStateTheIndexTheHistoryAndTheRecord()
        {
            // (as §Latest release gave it until §HB, which moved it at `v0.6.1`'s publication; V061PublicationTests reads it since)
            string Latest = MovedHB("Latest release");
            foreach (string Value in new[] { "`v0.6.0`, Latest and immutable", TagObject, Commit, Tree, "GitHub release " + ReleaseId, RunId, Body, Image,
                "immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation", "`0.6.0`, `0.6` and `latest` at `" + Image + "`" })
            {
                Assert.That(Latest, Does.Contain(Value), "current-state.md §Latest release gives " + Value);
            }
            Assert.That(Current(), Does.Not.Contain("`v0.5.0`, Latest").And.Not.Contain("`v0.4.0`, Latest").And.Not.Contain("`v0.3.0`, Latest"), "v0.5.0, v0.4.0 and v0.3.0 are no longer Latest");
            // (since §GG the run's two attempts: the first published nothing, the second was the approved rerun of its failed job;
            // since §GJ the current state says the second and points to §GG for the rest, its former line moved to §GJ)
            Assert.That(Latest, Does.Contain("- Release run #236 (48177454681) published it at its attempt 2, the maintainer's approved failed-job rerun; its first attempt, the pre-tag dry run #235 and candidate #234: §GG."));
            Assert.That(MovedGJ("§Latest release: Release run #236 and the runs before it"), Does.Contain("attempt 1 published nothing, its native osx-arm64 smoke test never given a hosted runner; attempt 2, the maintainer's approved failed-job rerun, ran it and the publication"));
            string Index = Section(Read("docs", "ai-context", "history", "README.md"), "Release index");
            Match Row = Regex.Match(Index, @"^\| `v0\.6\.0` \|[^\n]*$", RegexOptions.Multiline);
            Assert.That(Row.Success, Is.True, "the release index has v0.6.0's row");
            foreach (string Value in new[] { "2026-12-08 23:17:55", "`" + TagObject[..8] + "` → `" + Commit[..7] + "`", "| " + RunId + " |", "| " + ReleaseId + " |", "§GG" })
            {
                Assert.That(Row.Value, Does.Contain(Value), "the release index's row gives " + Value);
            }
            // (until §HB the last; since §HB v0.6.1's follows it, since §HQ v0.7.0's and since §IJ v0.7.1's)
            Assert.That(Index.TrimEnd().Split('\n').Where(L => L.StartsWith("| `v", StringComparison.Ordinal)).SkipLast(3).Last(), Is.EqualTo(Row.Value), "v0.6.0's row is the last but v0.6.1's, v0.7.0's and v0.7.1's");
            string Entry = ReleaseEntry();
            string Record_ = Record();
            foreach (string Value in new[] { TagObject, Commit, Tree, ReleaseId, RunId, Body, Image })
            {
                Assert.That(Entry, Does.Contain(Value), "the release history gives " + Value);
                Assert.That(Record_, Does.Contain(Value), "§GG gives " + Value);
            }
            // the record says what did not happen: one recovery rerun, then none
            Assert.That(Record_, Does.Contain("The loop stopped at it; no other rerun was requested.").And.Contain("**TD-79 did not occur.**")
                .And.Contain("No rerun but the three approved ones (#235's attempts 2 and 3, #236's attempt 2), no second dispatch"));

            // v0.5.0 stays as published (§FY): its row, its entry, its record and its image, no longer Latest
            Assert.That(Latest, Does.Contain("`v0.5.0` is release " + ReleaseId050 + " (tag object `" + TagObject050[..8] + "…` on `" + Commit050[..7] + "`, body `" + Body050[..8] + "…`, §FY)")
                .And.Contain("`0.5.0` and `0.5` unchanged at `" + Image050 + "`").And.Contain("are immutable and no longer Latest"));
            Assert.That(Index, Does.Contain("| `v0.5.0` | 2026-12-06 22:00:04 | `" + TagObject050[..8] + "` → `" + Commit050[..7] + "` | " + RunId050 + " | " + ReleaseId050 + " | §FY |"));
            string Entry050 = ReleaseEntry050(), Record050_ = Record050();
            foreach (string Value in new[] { TagObject050, Commit050, Tree050, ReleaseId050, RunId050, Body050, Image050 })
            {
                Assert.That(Entry050, Does.Contain(Value), "the release history keeps v0.5.0's " + Value);
                Assert.That(Record050_, Does.Contain(Value), "§FY keeps " + Value);
            }
            Assert.That(Record050_, Does.Contain("attempt 1, never rerun").And.Contain("nothing rerun, dispatched a second time or recovered").And.Contain("**TD-79 did not occur**"));
            Assert.That(Record_, Does.Contain("`v0.5.0` among them (release 471572897, tag object `9bad1e75…` on `5945913`, body `7f479764…`, 17 assets), no longer Latest and otherwise unchanged"));

            // v0.4.0 stays as published (§FM): its row, its entry, its record and its image
            Assert.That(Index, Does.Contain("| `v0.4.0` | 2026-12-05 13:48:58 | `" + TagObject040[..8] + "` → `" + Commit040[..7] + "` | " + RunId040 + " | " + ReleaseId040 + " | §FM |"));
            string Entry040 = ReleaseEntry040(), Record040_ = Record040();
            foreach (string Value in new[] { TagObject040, Commit040, Tree040, ReleaseId040, RunId040, Body040, Image040 })
            {
                Assert.That(Entry040, Does.Contain(Value), "the release history keeps v0.4.0's " + Value);
                Assert.That(Record040_, Does.Contain(Value), "§FM keeps " + Value);
            }
            Assert.That(Record040_, Does.Contain("no rerun").And.Contain("MX18b"));
            Assert.That(Record_, Does.Contain("`0.4.0` and `0.4` at `" + Image040 + "`"), "§GG: v0.4.0's GHCR tags did not move");
        }

        // ---- the website ----

        [Test]
        public void TheSite_NamesV071_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized()
        {
            // D170: the site names the current published release and no other version (an address such as 127.0.0.1 is none);
            // since §IL v0.7.1, after v0.7.0 (§HT), v0.6.1 (§HD), v0.6.0 (§GJ), v0.5.0 (§FZ) and v0.4.0 (§FN); WebsiteTests reads where it names it
            List<string> Versions = Matches(SiteTexts().Select(T => (T.Name, Regex.Replace(T.Text, @"\b\d{1,3}(\.\d{1,3}){3}\b", " "))), @"\bv?\d+\.\d+\.\d+\b|\bversion \d", Loose);
            Assert.That(Versions.Where(V => !V.EndsWith(": 0.7.1", StringComparison.Ordinal) && !V.EndsWith(": v0.7.1", StringComparison.Ordinal)), Is.Empty,
                "the site names no version but 0.7.1 (D170):\n" + string.Join("\n", Versions));
            Assert.That(Versions, Is.Not.Empty, "the site names the release it was written for");
            // the list of the changes between v0.5.0 and v0.6.0, as the current state kept it until the publication, moved to §GG:
            // since §GA the site's deployment is recorded; since §GE v0.6.0's PR 4 has its identities and the candidate's records
            // pull request is the one after it; since §GF that one has its identities and the acceptance's and fragment's records
            // pull request follows it; the unreleased programs change, the README's release note and the site do not
            string Changes = ChangesSince050();
            Assert.That(Changes, Does.StartWith("The changes between `v0.4.0` and `v0.5.0`: `history/validation/fv_v0.5.0.md` §FY")
                .And.Contain("Since §FZ `site/` names it the current release too, in the hero's current-release line and the download buttons, which lead to its release page beside the Releases page (D170); Pages run #4 deployed it (§GA).")
                .And.Contain("and PR #226 (§FZ) meets `v0.5.0`'s (RF05, RV17)")
                .And.Contain("PR #227's in §GB; PR #228's in §GC; PR #229's in §GD; PR #230's in §GE; PR #231's in §GF; PR #232's is owed to the next record.")
                .And.Contain("(tests and records only; no product code, workflow or site change): PR #227 (`533416b`, merged as `ac00254`); §GA.")
                .And.Contain("(D181; PS-01's behavior, PS-02, PS-03 and PS-05; product code, tests and records; no workflow or site change): PR #228 (`31a3f6b`, merged as `3624418`); §GB.")
                .And.Contain("(D182; PS-04, PS-06, PS-08, PS-09, PS-11, PS-14 and PS-01's words, TD-87's three host tests; product code, tests and records; no workflow or site change): PR #229 (`1e851de`, merged as `d57cedd`); §GC.")
                .And.Contain("(D183, D184; PS-16's evidence with two small corrections it proved, PS-17's corrections, the parity record, the notes' draft, the candidate's plan and the roadmap's order; product code (three files), tests and records; no workflow or site change): PR #230 (`452cf2f`, merged as `456a23f`); §GD.")
                .And.Contain("- **`v0.6.0`'s candidate #234 and its records** (D185; documents and tests only; no product code, workflow or site change): PR #231 (`c09ade3`, merged as `a5ff75a`); §GE.")
                .And.Contain("- **`v0.6.0`'s candidate #234 accepted, its curated notes fragment and the console guide's correction** (D186; the fragment, documents and tests only; no product code, workflow or site change): PR #232; §GF.")
                .And.Contain("`v0.6.0`'s pull requests change the unreleased programs only.")
                .And.Contain("The README's release note, Docker command and screenshots (`ss18` shows a sentence PR 3 changed) and the site still show the published `v0.5.0`; they change only with `v0.6.0`'s publication (the site after it, with its own approval, D87)."));
            // since §GG the current state's list starts again after v0.6.0; since §GH it gives the records pull request's commits;
            // since §GJ the README's pull request's commits and the site's update, which names v0.6.0 and copies ss18; since §GL the
            // site's update's commits, its deployment recorded (§GK), and the Unraid milestone's records pull request; since §GM
            // that one's commits and `v0.6.1`'s records and scope lock (D188); since §GN that one's commits and `v0.6.1`'s library
            // pull request; since §GO that one's commits and the adapters' pull request, with the README and site account short
            // (its former text in §GO); since §GX PR #247's commits and candidate #245's records pull request; since §GY that one's
            // commits and TD-90's correction pull request; since §GZ that one's commits and TD-90's final record pull request; since
            // §HA that one's commits and D193's records pull request
            // (until §HB; since §HB the list is in §HB, moved whole at v0.6.1's publication)
            string Since = ChangesSinceV060UntilHB();
            Assert.That(Since, Does.StartWith("\nThe changes between `v0.5.0` and `v0.6.0`: `history/validation/gc_v0.6.0.md` §GG")
                .And.Contain("- **`v0.6.0`'s publication records:** PR #233 (`c77db44`, merged as `9e8483a`); §GG.")
                .And.Contain("- **`v0.6.0`'s README publication-time edits** (the screenshot `ss18` recaptured): PR #234 (`0234d7c`, merged as `88a5246`); §GH.")
                .And.Contain("- **The site's update for `v0.6.0`:** PR #235 (`1e24921`, merged as `f1ba09c`); §GJ.")
                .And.Contain("- **The Unraid Community Applications milestone's read-only audit and scope lock** (D187; `unraid-ca-plan.md`): PR #236 (`bfd43fd`, merged as `b53bd50`); §GL.")
                .And.Contain("- **`v0.6.1`'s records and scope lock: container-aware Beam** (D188; `v0.6.1-plan.md`, ER-49 to ER-51 amended): PR #237 (`dbeda73`, merged as `4572250`); §GM.")
                .And.Contain("- **`v0.6.1`'s library part: container-aware Beam receiving** (D188, no new decision; the library and its tests): PR #238 (`f6f2607`, merged as `8de768f`); §GN.")
                .And.Contain("- **`v0.6.1`'s adapters, container metadata, documentation and release Beam smoke test** (D188, no new decision;").And.Contain("the guides): PR #239 (`ac2571c`, merged as `5d9f96a`); §GO.")
                .And.Contain("- **`v0.6.1`'s readiness** (D188, no new decision; documents and tests): PR #240 (`0278f13`, merged as `fcb4e91`); §GP.")
                .And.Contain("- **`v0.6.1`'s Send settings by Beam correction** (D189; one shared destination question in the three interfaces, with candidate #240's outcome): PR #241 (`facffbb`, merged as `1ab5632`); §GQ.")
                .And.Contain("- **`v0.6.1`'s readiness revalidated after D189** (no new decision; the README's table of interfaces, the readiness, the notes' draft and the candidate plan, PR #241's completion; documents and tests): PR #242 (`d973994`, merged as `403966f`); §GR.")
                .And.Contain("- **TD-88's correction: a Windows test helper's race** (no new decision; tests and documents, PR #242's completion): PR #243 (`28afda2`, merged as `8b251f5`); §GS.")
                .And.Contain("- **`v0.6.1`'s candidate #242 accepted, its personal-test gate closed and its curated notes** (D190; TD-88 resolved, PR #243's completion; documents, tests and `.github/release-notes/v0.6.1.md`): PR #244 (`7b6fba6`, merged as `d04cddc`); §GT.")
                .And.Contain("- **`v0.6.1`'s interactive console: one current screen** (D191; candidate #242 superseded for the release, PR #244's completion; the library, tests and documents): PR #245 (`9feec80`, merged as `62abeec`); §GU.")
                .And.Contain("- **`v0.6.1`'s desktop GUI and web UI words** (D192; the curated notes' Unraid sentence, PR #245's completion; the library, both applications, tests and documents): PR #246 (`b2d3ccf`, merged as `789f199`); §GV.")
                .And.Contain("- **TD-89's correction: a browser's NetLog cut in its end** (no new decision; PR #246's completion; tests and documents): PR #247 (`42a3616`, merged as `ae11feb`); §GW.")
                .And.Contain("- **`v0.6.1`'s candidate #245 and TD-89's resolution** (no new decision; PR #247's completion; documents and tests): PR #248 (`73cac7d`, merged as `9f11240`); §GX.")
                .And.Contain("- **TD-90's correction: a Beam test's timing** (no new decision; PR #248's completion; tests and documents): PR #249 (`032d087`, merged as `ca803a2`); §GY.")
                .And.Contain("- **TD-90 resolved** (no new decision; PR #249's completion; documents and tests): PR #250 (`4c550a3`, merged as `5c8fab1`); §GZ.")
                .And.Contain("- **Candidate #245 accepted and the pre-tag dry run authorized** (D193; PR #250's completion; documents and tests): PR #251; §HA.")
                .And.Contain("PR #249's in §GZ; PR #250's in §HA; PR #251's is owed to the next record. The earlier ones: §GF to §GY. What each pull request above changed and left unchanged, as this list said it until §HA: §GP to §HA.")
                .And.Contain("README and site (D87): the README (§GH) and `site/` (§GJ; deployed and matched live, §GK) name the published `v0.6.0` as the current release, and the site's copy of `ss18` is the README's byte for byte;")
                .And.Contain("Website sync is met for every published release up to `v0.6.0` (PR #235, §GJ). Former text: §GG, §GH, §GJ, §GL, then §GO.")
                .And.Not.Contain("still names `v0.5.0`").And.Not.Contain("`v0.6.0`'s is owed").And.Not.Contain("the README still names").And.Not.Contain("PR #235's, with its Pages deployment, is owed")
                .And.Not.Contain("are owed to the next record"));
            // (TD-90's resolution's line and the merges line as the list said them from §GZ until §HA)
            Assert.That(MovedHA("§Changes on `master` since `v0.6.0`: the line of PR #250 and the merges line"), Does.StartWith("- **TD-90 resolved** (no new decision; PR #249's completion; documents and tests): PR #250; §GZ.")
                .And.EndWith("PR #248's in §GY; PR #249's in §GZ; PR #250's is owed to the next record. The earlier ones: §GF to §GX. What each pull request above changed and left unchanged, as this list said it until §GZ: §GP to §GZ."));
            // (TD-90's correction's line and the merges line as the list said them from §GY until §GZ)
            Assert.That(MovedGZ("§Changes on `master` since `v0.6.0`: the line of PR #249 and the merges line"), Does.StartWith("- **TD-90's correction: a Beam test's timing** (no new decision; PR #248's completion; tests and documents): PR #249; §GY.")
                .And.EndWith("PR #247's in §GX; PR #248's in §GY; PR #249's is owed to the next record. The earlier ones: §GF to §GW. What each pull request above changed and left unchanged, as this list said it until §GY: §GP to §GY."));
            // (the wording correction's line and the merges line as the list said them from §GV until §GW)
            Assert.That(MovedGW("§Changes on `master` since `v0.6.0`: the line of PR #246 and the merges line"), Does.StartWith("- **`v0.6.1`'s desktop GUI and web UI words** (D192; the curated notes' Unraid sentence, PR #245's completion; the library, both applications, tests and documents): PR #246; §GV.")
                .And.EndWith("PR #244's in §GU; PR #245's in §GV; PR #246's is owed to the next record. The earlier ones: §GF to §GT. What each pull request above changed and left unchanged, as this list said it until §GV: §GP to §GV."));
            // (the console correction's line and the merges line as the list said them from §GU until §GV)
            Assert.That(MovedGV("§Changes on `master` since `v0.6.0`: the line of PR #245"), Is.EqualTo("- **`v0.6.1`'s interactive console: one current screen** (D191; candidate #242 superseded for the release, PR #244's completion; the library, tests and documents): PR #245; §GU."));
            Assert.That(MovedGV("§Changes on `master` since `v0.6.0`: the merges line"), Does.StartWith("Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #243's in §GT; PR #244's in §GU; PR #245's is owed to the next record. The earlier ones: §GF to §GS. What each pull request above changed and left unchanged, as this list said it until §GU: §GP to §GU."));
            // (the acceptance's line and the merges line as the list said them from §GT until §GU)
            Assert.That(MovedGU("§Changes on `master` since `v0.6.0`: the line of PR #244"), Is.EqualTo("- **`v0.6.1`'s candidate #242 accepted, its personal-test gate closed and its curated notes** (D190; TD-88 resolved, PR #243's completion; documents, tests and `.github/release-notes/v0.6.1.md`): PR #244; §GT."));
            Assert.That(MovedGU("§Changes on `master` since `v0.6.0`: the merges line"), Does.StartWith("Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #242's in §GS; PR #243's in §GT; PR #244's is owed to the next record. The earlier ones: §GF to §GR. What each pull request above changed and left unchanged, as this list said it until §GT: §GP to §GT."));
            // (TD-88's correction's line and the merges line as the list said them from §GS until §GT)
            Assert.That(MovedGT("§Changes on `master` since `v0.6.0`: the line of PR #243"), Is.EqualTo("- **TD-88's correction: a Windows test helper's race** (no new decision; tests and documents, PR #242's completion): PR #243; §GS."));
            Assert.That(MovedGT("§Changes on `master` since `v0.6.0`: the merges line"), Does.StartWith("Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #241's in §GR; PR #242's in §GS; PR #243's is owed to the next record. The earlier ones: §GF to §GQ."));
            // (the revalidation's line and the merges line as the list said them from §GR until §GS)
            Assert.That(MovedGS("§Changes on `master` since `v0.6.0`: the line of PR #242"), Is.EqualTo("- **`v0.6.1`'s readiness revalidated after D189** (no new decision; the README's table of interfaces, the readiness, the notes' draft and the candidate plan, PR #241's completion; documents and tests): PR #242; §GR."));
            Assert.That(MovedGS("§Changes on `master` since `v0.6.0`: the merges line"), Does.StartWith("Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #240's in §GQ; PR #241's in §GR; PR #242's is owed to the next record. The earlier ones: §GF to §GP."));
            // (the Send correction's line and the merges line as the list said them from §GQ until §GR)
            Assert.That(MovedGR("§Changes on `master` since `v0.6.0`: the line of PR #241"), Is.EqualTo("- **`v0.6.1`'s Send settings by Beam correction** (D189; one shared destination question in the three interfaces, with candidate #240's outcome): PR #241; §GQ."));
            Assert.That(MovedGR("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #239's in §GP; PR #240's in §GQ; PR #241's is owed to the next record. The earlier ones: §GF to §GO. What each pull request above changed and left unchanged, as this list said it until §GQ: §GP, §GQ."));
            // (the readiness pull request's line and the merges line as the list said them from §GP until §GQ)
            Assert.That(MovedGQ("§Changes on `master` since `v0.6.0`: the line of PR #240"), Does.Contain("no product, Dockerfile, README, site, workflow, release-policy or template change): PR #240; §GP."));
            Assert.That(MovedGQ("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #238's in §GO; PR #239's in §GP; PR #240's is owed to the next record. The earlier ones: §GF to §GN. What each pull request above changed and left unchanged, as this list said it until §GP: §GP."));
            // the list as it stood until §GP, which keeps it: what each pull request changed and left unchanged
            Assert.That(MovedGP("§Changes on `master` since `v0.6.0`: the lines of PR #233 to PR #239"),
                Does.StartWith("- **`v0.6.0`'s publication records** (no decision; documents and tests only; no product, README, workflow or site change): PR #233 (`c77db44`, merged as `9e8483a`); §GG.")
                .And.Contain("- **The site's update for `v0.6.0`** (no decision; the site's current release and its copy of `ss18`, with PR #234's completion in §GI; site, tests and records; no product, README or workflow change): PR #235 (`1e24921`, merged as `f1ba09c`); §GJ.")
                .And.Contain("- **`v0.6.1`'s records and scope lock: container-aware Beam** (D188; the Unraid milestone's evidence since PR #236 and its corrected plan, `v0.6.1-plan.md`, ER-49 to ER-51 amended as approved rules, PR #236's completion; documents and tests only; no product, Dockerfile, README, site, workflow or template change): PR #237 (`dbeda73`, merged as `4572250`); §GM.")
                .And.EndWith("with PR #238's completion; no README, site, workflow or template change): PR #239; §GO."));
            Assert.That(MovedGP("§Changes on `master` since `v0.6.0`: the merges line"), Is.EqualTo("Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #235's, with its Pages deployment, in §GK; PR #236's in §GM; PR #237's in §GN; PR #238's in §GO; PR #239's is owed to the next record. The earlier ones: §GF to §GI."));
            // the README and site account as it stood until §GO, which keeps it
            Assert.That(MovedGO("§Changes on `master` since `v0.6.0`: README and site, and Website sync"),
                Does.Contain("since §GH the README names the published `v0.6.0` as the current release (its note, linked to its release page beside the latest release, and its Docker command's tag), and its screenshot `ss18`, recaptured from the release commit, shows `v0.6.0`'s words.")
                .And.Contain("Since §GJ `site/` names `v0.6.0` too, in the hero's current-release line and the download buttons, which lead to its release page beside the Releases page (D170), and its copy of `ss18` is the README's byte for byte (D87); its merge deployed it through `pages.yml`, and the live site matched the merged tree file by file (§GK).")
                .And.Contain("PR #226 (§FZ) `v0.5.0`'s, and PR #235 (§GJ; its deployment, §GK) `v0.6.0`'s."));
            // the same at §GN, as the current state said it until PR #238's completion (moved to §GO)
            Assert.That(MovedGO("§Changes on `master` since `v0.6.0`: PR #238's line"), Does.EndWith("no adapter, presentation, Dockerfile, workflow, README, site or template change): PR #238; §GN."));
            Assert.That(MovedGO("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #236's in §GM; PR #237's in §GN; PR #238's is owed to the next record."));
            // the same at §GM, as the current state said it until PR #237's completion (moved to §GN)
            Assert.That(MovedGN("§Changes on `master` since `v0.6.0`: PR #237's line"), Does.EndWith("no product, Dockerfile, README, site, workflow or template change): PR #237; §GM."));
            Assert.That(MovedGN("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #235's, with its Pages deployment, in §GK; PR #236's in §GM; PR #237's is owed to the next record."));
            // the same at §GL, as the current state said it until PR #236's completion (moved to §GM)
            Assert.That(MovedGM("§Changes on `master` since `v0.6.0`: PR #236's line"), Does.EndWith("no product, README, site, workflow or template change): PR #236; §GL."));
            Assert.That(MovedGM("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #234's in §GI; PR #235's, with its Pages deployment, in §GK; PR #236's is owed to the next record."));
            // the same at §GJ, as the current state said it until PR #235's completion (moved to §GL)
            Assert.That(MovedGL("§Changes on `master` since `v0.6.0`: PR #235's line"), Is.EqualTo("- **The site's update for `v0.6.0`** (no decision; the site's current release and its copy of `ss18`, with PR #234's completion in §GI; site, tests and records; no product, README or workflow change): PR #235; §GJ."));
            Assert.That(MovedGL("§Changes on `master` since `v0.6.0`: the merges line and the README and site line"), Does.Contain("PR #233's in §GH; PR #234's in §GI; PR #235's, with its Pages deployment, is owed to the next record.")
                .And.Contain("its merge publishes it through `pages.yml`, and that deployment and the live site's check are owed to the next record."));
            Assert.That(MovedGL("§Changes on `master` since `v0.6.0`: Website sync"), Does.Contain("and PR #235 (§GJ) meets `v0.6.0`'s, its deployment owed to the next record."));
            // the same at §GH, as the current state said it until the site's update (moved to §GJ)
            Assert.That(MovedGJ("§Changes on `master` since `v0.6.0`: PR #234's line"), Is.EqualTo("- **`v0.6.0`'s README publication-time edits** (no decision; the README's note and Docker command, the published-version example of two guides, the screenshot `ss18` recaptured, documents and tests; no product, workflow or site change): PR #234; §GH."));
            Assert.That(MovedGJ("§Changes on `master` since `v0.6.0`: the merges line and the README and site line"), Does.Contain("PR #232's in §GG; PR #233's in §GH; PR #234's is owed to the next record.")
                .And.Contain("`site/` still names `v0.5.0` (§FZ; Pages run #4, §GA), and its copy of `ss18` is the README's former image: its update for `v0.6.0` is owed, with its own approval, refreshes that copy (D87) and is published by its merge (D170)."));
            Assert.That(MovedGJ("§Changes on `master` since `v0.6.0`: Website sync"), Does.Contain("`v0.6.0`'s is owed."));
            // the same at §GG, as the current state said it until the README's edits (moved to §GH)
            Assert.That(MovedGH("§Changes on `master` since `v0.6.0`: its list"), Does.StartWith("- **`v0.6.0`'s publication records** (no decision; documents and tests only; no product, README, workflow or site change): PR #233; §GG.")
                .And.Contain("PR #232's in §GG; PR #233's is owed to the next record.")
                .And.Contain("the README still names `v0.5.0` as the current release (its note and its Docker command's tag, RV17, §FY), and its screenshot `ss18` shows a sentence `v0.6.0`'s PR 3 changed; its publication-time edits for `v0.6.0` are owed, with their own approval.")
                .And.Contain("`site/` still names `v0.5.0` (§FZ; Pages run #4, §GA); its update for `v0.6.0` is owed after them, with its own approval, and its merge publishes it (D170)."));
            Assert.That(Section(Current(), "Changes on `master` since `v0.5.0`"), Is.EqualTo("\nUntil `v0.6.0`'s publication: this section's list moved unchanged to `history/validation/gc_v0.6.0.md` §GG on 2026-12-08.\n"));
            // what the current state authorizes since §GU: the console's correction only, then a stop for Microsoft 365 Copilot's
            // review (from §GT until §GU: candidate #242's records and `v0.6.1`'s curated notes only, then a stop before the pre-tag
            // dry run, moved to §GU; from §GS until §GT: TD-88's tests-only correction only, then a stop before a new candidate's
            // dispatch, moved to §GT); every later release step, the site, the template repository, Unraid and the portal stay closed
            // (BeamContainerScopeTests reads the scope lock; V061ConsoleScreenTests the state since §GU)
            string Position = Section(Current(), "Roadmap position");
            Match Authorized = Regex.Match(Position, @"^- Authorized now \([^\n]*(?:\n  [^\n]*)*", RegexOptions.Multiline);
            Assert.That(Authorized.Success, Is.True);
            // (from §GU until §GV the console correction alone, moved to §GV; from D192 until §GW the wording correction alone, moved to
            // §GW; from §GW until §GX TD-89's tests-only correction alone, moved to §GX; from §GX until §GY candidate #245's one
            // dispatch, its validation, builds and records, moved to §GY; from §GY until §GZ TD-90's tests-only correction alone, moved
            // to §GZ; from §GZ until §HA TD-90's final record alone, moved to §HA; from §HA until §HB D193's records and one pre-tag dry
            // run, moved to §HB; from §HB until §HC the maintainer's G8: the tag, its publication, its verification and these records,
            // moved to §HC; from §HC until §HD the maintainer's G10: the README's edits, with the guides, screenshots and records they
            // need, moved to §HD; from §HD until §HE the maintainer's G10 website instruction: the site's update and its deployment,
            // moved to §HE; from §HE until §HF the deployment's record, moved to §HF; from §HF until §HG the Unraid milestone's closing
            // records, moved to §HG; from §HG until §HH v0.7.0's PR A, its records alone, moved to §HH; from §HH until §HI v0.7.0's PR B,
            // the hosted web infrastructure, moved to §HI; from §HI until §HJ v0.7.0's PR C, the desktop GUI's integration, moved to §HJ;
            // from §HJ until §HK v0.7.0's PR D, the local network's choice, moved to §HK; from §HK until §HL v0.7.0's PR E, the native
            // validation and the packaging checks, moved to §HL; from §HL until §HM v0.7.0's PR F, the user documentation and
            // screenshots, moved to §HM; from §HM until §HN v0.7.0's release readiness, moved to §HN; from §HN until §HO candidate #253's
            // acceptance records, moved to §HO; from §HO until §HP v0.7.0's curated notes, moved to §HP; from §HP until §HQ the routing
            // table's move, moved to §HQ; from §HQ until §HR v0.7.0's publication records,
            // moved to §HR; from §HR until §HS a GUI test's correction, TD-93, moved to §HS; from §HS until §HT the README's edits for v0.7.0,
            // moved to §HT; from §HT until §HU the site's update for v0.7.0, moved to §HU; from §HU until §HV v0.7.1's PR 1, its decisions and plan, moved to §HV: V071PlanTests; from §HV until §HW its PR 2, the shared
            // notification infrastructure, moved to §HW: V071InfrastructureTests; from §HW until §HX a web test's correction, TD-95,
            // moved to §HX: V071PageFocusTests; from §HX until §HY TD-94's correction, moved to §HY: V071TimeLimitTests;
            // from §HY until §HZ v0.7.1's PR 3, moved to §HZ: V071PushoverLibraryTests;
            // from §HZ until §IA v0.7.1's PR 4, moved to §IA: V071InterfacesTests;
            // from §IA until §IB v0.7.1's PR 5, moved to §IB: V071PortabilityTests;
            // from §IB until §IC v0.7.1's PR 6, moved to §IC: V071GuidesTests;
            // from §IC until §ID TD-97's correction, moved to §ID: V071BeamEndTests;
            // from §ID until §IE the readiness corrections' first pull request, moved to §IE: V071ReadinessFixesTests;
            // from §IE until §IF their second, the Windows CI job's test selection, moved to §IF: V071WindowsSelectionTests;
            // from §IF until §IG their third, the readiness documents, the notes' draft and the generated notes, moved to §IG: V071ReadinessTests;
            // from §IG until §IH YamlDotNet 18.1.2 with candidate #272's records, moved to §IH: V071Candidate272Tests;
            // from §IH until §II candidate #274's acceptance (D209) and its records, moved to §II: V071Candidate274Tests;
            // from §II until §IJ the curated notes (D210) and their records, moved to §IJ: V071CuratedNotesTests;
            // from §IJ until §IK the publication's records, moved to §IK: V071PublicationTests;
            // from §IK until §IL the README's edits, moved to §IL: V071ReadmeTests; since §IL the site's update: V071WebsiteTests;
            // from §IM until §IN the closeout's records, moved to §IN: V071SiteDeploymentTests; since §IN v0.7.2's pull requests, each record moving the former one's: V072PlanTests)
            Assert.That(Authorized.Value, Does.StartWith("- Authorized now (the maintainer's \"looks good approved\" of 2027-01-02 UTC, on candidate #288): its acceptance (D215), the curated notes' fragment (D216), their records (§IV) and their pull request; then stop for the maintainer's review, before its merge."));
            Assert.That(MovedIV("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"start the release steps once #296 is merged\" of 2027-01-02 UTC): `v0.7.2`'s readiness review, its corrections inside the scope, the Windows CI job's list, the readiness documents and their records (§IU), and their pull request; then stop for the maintainer's review, before its merge."), "from §IU until §IV");
            Assert.That(MovedIU("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"approved, yes add it\" of 2027-01-02 UTC): PR #295's merge, done, and `v0.7.2`'s PR 7, its guides, its examples, its integration check and its records (§IT), and its pull request; then stop for the maintainer's review, before its merge."), "from §IT until §IU");
            Assert.That(MovedIT("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"approved, yes add it\" of 2027-01-02 UTC): the same preview sentences for email's and ntfy's servers, in `v0.7.2`'s PR 6 (§IS); PR #295's merge once its checks pass; then PR 7, the guides, the examples and the integration check, and its pull request; then stop for the maintainer's review, before its merge."), "from §IS until §IT");
            Assert.That(MovedIS("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"passed testing, merge both and start the webhook\" of 2027-01-02 UTC): the merges of PR #292 and PR #293, done, and `v0.7.2`'s PR 5, its tests, its documents and its records (§IR), and its pull request; then stop for the maintainer's review, before its merge."), "from §IR until §IS");
            Assert.That(MovedIR("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"I'm not doing that, build settings first\" of 2027-01-02 UTC): `v0.7.2`'s PR 4, its tests, its documents and its records (§IQ), and its pull request; then stop for the maintainer's review of it and of PR #292, before either merge."), "from §IQ until §IR");
            Assert.That(MovedIQ("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"passed testing, merge it and start PR 3\" of 2027-01-02 UTC): `v0.7.2`'s PR 3, its tests, its documents and its records (§IP), with PR #291's completion").And.Contain("its pull request; then stop for the maintainer's review, before its merge."), "from §IP until §IQ");
            Assert.That(MovedIP("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's \"yes\" of 2027-01-01 to merging PR #290 and building PR 2): `v0.7.2`'s PR 2, its tests, its documents and its records (§IO), with PR #290's completion").And.Contain("its pull request; then stop for the maintainer's review, before its merge."), "from §IO until §IP");
            Assert.That(MovedIO("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's request and answers of 2027-01-01, D211, D212): `v0.7.2`'s PR 1, its decisions, its plan, the roadmap's line and their records (§IN)").And.Contain("its pull request; then stop for the maintainer's review, before its merge."), "from §IN until §IO");
            Assert.That(MovedIN("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-23 UTC for G10's final records, after Microsoft 365 Copilot's review of §IL's report): the record of PR #288's completion, its Pages deployment and the live site's check, and `v0.7.1`'s closeout (§IM)").And.Contain("their pull request and its merge, which changes no site file and starts no deployment; then stop for Microsoft 365 Copilot's review."), "from §IM until §IN");
            Assert.That(MovedIM("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-23 UTC for G10's second phase, after Microsoft 365 Copilot's review of §IK's report): the site's update for the published `v0.7.1` and its records (G10's site part, §IL)").And.Contain("their pull request and its merge, whose push deploys the site through `pages.yml`, and that deployment's check; then stop for Microsoft 365 Copilot's review."), "from §IL until §IM");
            Assert.That(MovedIL("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-22 UTC for G10's first phase, after Microsoft 365 Copilot's review of §IJ's report): the README's publication-time edits for `v0.7.1` and their records alone (G10's README part, §IK)").And.Contain("their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIJ("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-22 UTC for G6, after Microsoft 365 Copilot's review of G5's report): the curated notes' fragment `.github/release-notes/v0.7.1.md` (D210)").And.Contain("their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedII("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-22 UTC for G5, after Microsoft 365 Copilot's review of candidate #274,").And.Contain("their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIH("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-22 UTC, \"yes, open the YamlDotNet upgrade PR\", after the report on CVE-2026-142212;").And.Contain("their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIG("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the second corrections' report): the readiness corrections' third pull request: the readiness assessment, the release notes' draft and the candidate plan").And.Contain("its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIF("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the first corrections' report): the readiness corrections' second pull request, the Windows CI job's test selection (the focused workflow change that instruction approved), its regression checks, its tests and its records (§IE), its pull request and its merge").And.Contain("; then stop."));
            Assert.That(MovedIE("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the read-only release-readiness audit of `v0.7.1`): the readiness corrections' first pull request, TD-99's and TD-96's corrections, Pushover's two credential files in the Windows owner-only test and Pushover's editor in the GUI's release smoke test, their tests and their records (§ID), its pull request and its merge; then stop."));
            Assert.That(MovedID("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #278): TD-97's correction, the web UI's Beam page written from one look, its tests and its records (§IC), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIC("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #277): `v0.7.1`'s PR 6, the user documentation, the examples, the screenshots, the image's description label and the final integration check, its tests and its records (D206, §IB), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIB("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #276): `v0.7.1`'s PR 5, the portability of the notification settings in Export, Import and Beam, its tests and its records (D205, §IA), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedIA("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #275): `v0.7.1`'s PR 4, the notification settings and test sends of the interactive console, the desktop GUI and the web UI for Pushover, `outputTo: Notifications` and email's switch, its tests and its records (D204, §HZ), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHZ("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR #274): `v0.7.1`'s PR 3, Pushover's shared-library configuration, validation, delivery and test-send infrastructure with `outputTo: Notifications` and email's own switch, its tests and its records (D203, §HY), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHY("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR #273): TD-94's correction, one time limit and a cancellation for a notification's whole HTTP request, its tests and its records (§HX), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHX("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR 2): the correction of the web test's race that failed post-merge CI #626 (TD-95, a test alone), its regression test and its records (§HW), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHW("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR 1): `v0.7.1`'s PR 2, the shared notification infrastructure with email's and ntfy's behavior unchanged, its tests and its records (D202, §HV), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHV("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review of the read-only audit): `v0.7.1`'s PR 1, its decisions, the roadmap's reconciliation, its plan and their records (D202, §HU), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHU("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review of the README's closeout): the site's update for the published `v0.7.0` with its records (G10's site part, §HT), its pull request and its merge, whose push deploys the site through `pages.yml`, and that deployment's check").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHT("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of TD-93's correction): the README's publication-time edits for `v0.7.0` and their records alone (G10's README part, §HS), their pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHS("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of PR #267's report and of CI #616): TD-93's correction alone, a GUI test with its regression tests and records (§HR), its pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHR("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of the completed `v0.7.0` report): these records alone (§HQ), their pull request and its merge").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHQ("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of G6's report): the routing table's move out of the core, its checks, tests and records (§HP)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHP("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval of G6, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's acceptance of G5): the curated notes' fragment and its records (D201, §HO)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHO("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of candidate #253's evidence: G5): the acceptance's records (D200, §HN)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHN("Roadmap position: authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR F: `v0.7.0`'s release readiness): the readiness assessment, the notes' draft and the candidate plan, their validation and records (§HM)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHM("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR E: `v0.7.0`'s PR F): the user documentation and screenshots, their validation and records (§HL)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHL("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR D: `v0.7.0`'s PR E, its workflow changes included): the native validation and packaging checks, their tests and records (D199, §HK)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHK("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR C: `v0.7.0`'s PR D): the local network's choice, its tests and records (D198, ER-54, §HJ)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHJ("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of PR B: `v0.7.0`'s PR C): the desktop GUI's integration, its tests and records (D197, ER-54, §HI)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHI("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of PR A: `v0.7.0`'s PR B): the hosted web infrastructure, its tests and records (D196, ER-54, §HH)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHH("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of the read-only audit: `v0.7.0`'s PR A): its records (D195, §HG, `v0.7.0-plan.md`)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHG("Roadmap position: authorized now, and not authorized"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-13 UTC: the Unraid milestone's documentation and record reconciliation): its records (§HF, D194)").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHF("Roadmap position: authorized now, and not authorized"), Does.StartWith("- Authorized now (the maintainer's G10 website instruction of 2026-12-12 UTC): the record of the site's deployment and its live check (§HE),").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHE("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's G10 website instruction of 2026-12-12 UTC): the site's update for the published `v0.6.1` (G10's site part),"));
            Assert.That(MovedHD("Roadmap position: authorized now, not authorized and next"), Does.StartWith("- Authorized now (the maintainer's G10 instruction of 2026-12-12 UTC): the README's publication-time edits for the published `v0.6.1`,").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHC("Roadmap position: authorized now, not authorized and next"), Does.StartWith("- Authorized now (the maintainer's G8 instruction of 2026-12-12 UTC): the tag `v0.6.1` on `72b4f3d`, pushed once,").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHB("Roadmap position: authorized now, not authorized and next"), Does.Contain("D193's records (§HA) and their merge, then one pre-tag dry run (G7) on it and its checks;").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedHA("Roadmap position: authorized now"), Does.Contain("TD-90's final record (§GZ) alone,").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedGZ("Roadmap position: authorized now"), Does.Contain("TD-90's tests-only correction alone (its tests, TD-90, record §GY),").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedGY("Roadmap position: authorized now"), Does.Contain("candidate #245's one dispatch, validation, Windows x64 and Linux x64 builds and records (§GX),").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedGY("Roadmap position: not authorized"), Does.Contain("a manual dispatch beyond #245's, another candidate, the pre-tag dry run, a rerun, more personal testing, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits"));
            Assert.That(MovedGX("Roadmap position: authorized now"), Does.Contain("TD-89's tests-only correction alone (the NetLog reader, its tests, record §GW, the status corrections),").And.Contain("; then stop for Microsoft 365 Copilot's review.")
                .And.Contain("Not authorized and not begun: a manual dispatch, another candidate, the pre-tag dry run,"));
            Assert.That(MovedGW("Roadmap position: authorized now"), Does.Contain("this wording correction's pull request alone (the desktop GUI's and the web UI's words,").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            Assert.That(MovedGV("Roadmap position: authorized now"), Does.Contain("this correction's pull request alone (the interactive console's one current screen,").And.Contain("; then stop for Microsoft 365 Copilot's review."));
            // (until §HA, moved unchanged there; from §HA until §HB one dispatch authorized and the closed list shorter, moved unchanged to §HB)
            string NotAuthorized = DocumentationTests.Sentences(MovedHB("Roadmap position: authorized now, not authorized and next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal));
            Assert.That(DocumentationTests.Sentences(MovedIG("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the separate final release-readiness review, a further change of the settings transfer,").And.Contain("a candidate or any later gate, the curated notes' fragment,"));
            Assert.That(DocumentationTests.Sentences(MovedIJ("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the pre-tag dry run (G7), the tag, a release, a publication, any dependency or product change,").And.Contain("the README's publication-time edits, a site change,"), "from §II until §IJ");
            Assert.That(DocumentationTests.Sentences(MovedIK("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the README's or the site's edits or a deployment (G10), a rerun, another dispatch,").And.Contain("any product code").And.Contain("an announcement"), "from §IJ until §IK");
            Assert.That(DocumentationTests.Sentences(MovedIM("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: a change of the guides or the examples, another deployment or a deployment's recovery, a rerun, another dispatch,").And.Contain("any product code").And.Contain("a manual Pages run").And.Contain("an announcement"), "from §IL until §IM");
            Assert.That(DocumentationTests.Sentences(Authorized.Value).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: that merge before the review, the pre-tag dry run (G7), the tag and every later step of `v0.7.2`, a site change, another deployment or a deployment's recovery,").And.Contain("any product code, any workflow or release-policy change").And.Contain("an announcement"), "since §IV");
            Assert.That(DocumentationTests.Sentences(MovedIN("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: a site change, another deployment or a deployment's recovery, a change of the guides, the examples or the documentation policy's checks, a rerun, another dispatch,").And.Contain("any product code").And.Contain("a manual Pages run").And.Contain("an announcement"), "from §IM until §IN");
            Assert.That(DocumentationTests.Sentences(MovedIL("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the site's update or a deployment (G10's site part), a change of the guides or the examples, a rerun, another dispatch,").And.Contain("any product code").And.Contain("an announcement"), "since §IK");
            Assert.That(DocumentationTests.Sentences(MovedII("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the curated notes' fragment (G6), the pre-tag dry run (G7), the tag, a release, a publication, any dependency or product change,"), "from §IH until §II");
            Assert.That(DocumentationTests.Sentences(MovedIH("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: a new candidate (its dispatch), the curated notes' fragment (G6), the pre-tag dry run (G7), the tag, a release, any other dependency or product change,"), "from §IG until §IH");
            Assert.That(DocumentationTests.Sentences(MovedIF("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the readiness corrections' third pull request, the separate final release-readiness review, `v0.7.1`'s release readiness, a further change of the settings transfer,"));
            Assert.That(DocumentationTests.Sentences(MovedIE("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the readiness corrections' second and third pull requests, `v0.7.1`'s release readiness, a further change of the settings transfer,"));
            Assert.That(DocumentationTests.Sentences(MovedID("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.1`'s release readiness, a further change of the settings transfer,"));
            Assert.That(DocumentationTests.Sentences(MovedIB("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.1`'s PR 6, its release readiness, a further change of the settings transfer,"));
            Assert.That(DocumentationTests.Sentences(MovedIA("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.1`'s PR 5 and every later one, a change of the settings transfer,"));
            Assert.That(DocumentationTests.Sentences(MovedHZ("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.1`'s PR 4 and every later one, an editor, page or menu for Pushover,"));
            Assert.That(DocumentationTests.Sentences(MovedHY("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.1`'s PR 3 and every later one, Pushover,"));
            Assert.That(DocumentationTests.Sentences(MovedHV("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.1`'s PR 2 and every later one, any product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version,").And.Contain("a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting,"), "since §HU PR 1 alone is authorized, and no deployment");
            Assert.That(DocumentationTests.Sentences(MovedHU("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,").And.Contain("a manual Pages run, another deployment or a deployment's recovery, a DNS, Cloudflare or Pages setting,"), "from §HT until §HU the site's one deployment, by its merge, was authorized");
            Assert.That(DocumentationTests.Sentences(MovedHT("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the site's update or a deployment (G10's site part), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,"), "from §HS until §HT G10's site part first");
            Assert.That(DocumentationTests.Sentences(MovedHS("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the README's or the site's edits or a deployment (G10), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,"), "from §HQ until §HS G10 whole");
            Assert.That(DocumentationTests.Sentences(MovedHQ("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the pre-tag dry run (G7), the tag (G8), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,"), "since §HB; from §HM until §HN the candidate first; from §HN until §HO G6, G7 and G8 first; from §HO until §HQ G7 and G8");
            Assert.That(DocumentationTests.Sentences(MovedHO("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: the curated notes' fragment (G6), the pre-tag dry run (G7), the tag (G8), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,"), "from §HN until §HO");
            Assert.That(DocumentationTests.Sentences(MovedHN("Roadmap position: authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: `v0.7.0`'s candidate (its dispatch, G2), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,"), "from §HM until §HN");
            Assert.That(DocumentationTests.Sentences(MovedHM("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next")).Single(S => S.StartsWith("Not authorized and not begun:", StringComparison.Ordinal)), Does.StartWith("Not authorized and not begun: a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,"), "from §HB until §HM");
            Assert.That(NotAuthorized, Does.Contain("a second dispatch, a rerun (CI #576's included), another candidate, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, a change of the notes, the product, a Dockerfile, workflow, release policy or README")
                .And.Contain("a change of `campertron-unraid`, the Unraid server, the portal or the GitHub App, Validate or Scan, a submission, a forum post")
                .And.Contain("a hosted setting or ruleset, discovery, a saved receiver, name resolution, `v0.7.0` or later work and an announcement"));
            Assert.That(MovedHA("Roadmap position: authorized now"), Does.Contain("a rerun (CI #576's included), a manual dispatch, another candidate, the pre-tag dry run, more personal testing, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits")
                .And.Contain("a change of `campertron-unraid`, of the Unraid server, of the portal or of the GitHub App, Validate or Scan, a submission, a forum post")
                .And.Contain("a hosted setting or ruleset, discovery, a saved receiver, name resolution, `v0.7.0` or later work and an announcement"));
            Assert.That(MovedGU("Roadmap position: authorized now"), Does.Contain("this records pull request alone (record §GT,").And.Contain("; then stop before the pre-tag dry run.")
                .And.Contain("a manual dispatch, the pre-tag dry run, a rerun, another candidate, more personal testing, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits"));
            Assert.That(MovedGT("Roadmap position: authorized now"), Does.Contain("TD-88's tests-only correction alone, with its regression tests, documents, record §GS, checks, merge, post-merge check and cleanup; then stop before a new candidate's dispatch.")
                .And.Contain("a candidate, a manual dispatch, a rerun, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits"));
            Assert.That(MovedGU("Roadmap position: next"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then the maintainer's separate approval of the pre-tag dry run"), "from §GT until §GU");
            Assert.That(MovedGX("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then a new candidate and its gates, each with its own approval"), "from §GU until §GX");
            Assert.That(MovedHA("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then candidate #245's later gates, each with its own approval"), "from §GX until §HA");
            // (from §HA until §HB, moved unchanged to §HB)
            Assert.That(MovedHB("Roadmap position: authorized now, not authorized and next"), Does.Contain("- Next: the pre-tag dry run (G7) on this pull request's merge and Microsoft 365 Copilot's review; then the tag (G8) and the later gates, each with its own approval")
                .And.Contain("The public announcement stays deferred (no version assigned, D169).").And.Not.Contain("it starts only after that review"));
            Assert.That(MovedGT("Roadmap position: next"), Does.Contain("- Next: this pull request's post-merge CI passed in both jobs at attempt 1 (TD-88, CB02) and Microsoft 365 Copilot's review of its report; then the maintainer's separate approval of a new candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2;")
                .And.Contain("The public announcement stays deferred (no version assigned, D169).").And.Not.Contain("it starts only after that review"));
            // the same at §GR, as the current state said it until TD-88 (moved to §GS): the README's table and the revalidation only
            Assert.That(MovedGS("Roadmap position: authorized now"), Does.Contain("the README's table of interfaces and `v0.6.1`'s readiness revalidation alone, with their tests, documents, record §GR, checks, merge, post-merge check and cleanup; then stop before a new candidate's dispatch."));
            Assert.That(MovedGS("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report; then the maintainer's separate approval of a new candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2;"));
            // the same at §GQ, as the current state said it until the revalidation (moved to §GR): the Send correction only
            Assert.That(MovedGR("Roadmap position: authorized now"), Does.Contain("`v0.6.1`'s Send settings by Beam correction alone (D189), with its tests, documents, record §GQ, checks, merge, post-merge check and cleanup; then stop."));
            Assert.That(MovedGR("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report; then the readiness revalidated and the maintainer's separate approval of a new candidate's dispatch (`v0.6.1-candidate-testing.md` §The gates, in order: G1, G2;"));
            // the same at §GP, as the current state said it until the Send correction (moved to §GQ): the readiness only, a
            // candidate's dispatch next
            Assert.That(MovedGQ("Roadmap position: authorized now"), Does.Contain("`v0.6.1`'s release-readiness preparation and final contained validation alone (the first part of `v0.6.1-plan.md` §The pull requests, in order: step 4), with its documents, tests, record §GP, checks, merge, post-merge check and cleanup; then stop before a candidate's dispatch."));
            Assert.That(MovedGQ("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report, then the maintainer's separate approval of the candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2;"));
            // the same at §GO, as the current state said it until the readiness pull request (moved to §GP): the adapters' pull
            // request only, the readiness and release sequence next
            Assert.That(MovedGP("Roadmap position: authorized now"), Does.Contain("`v0.6.1`'s pull request for the adapters, the container metadata, the documentation and the release Beam smoke test alone (`v0.6.1-plan.md` §The pull requests, in order: step 3), with its tests, record §GO, checks, merge, post-merge check and cleanup; then stop.")
                .And.Contain("Not authorized and not begun: `v0.6.1`'s readiness, a candidate, a dispatch, a rerun, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits"));
            Assert.That(MovedGP("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report, then the separate approval of `v0.6.1`'s readiness and release sequence, the one next step (`v0.6.1-plan.md` §The pull requests, in order: step 4:"));
            // the same at §GN, as the current state said it until the adapters' pull request (moved to §GO): the library pull
            // request only, the adapters' next
            string AuthorizedGN = MovedGO("Roadmap position: authorized now");
            Assert.That(AuthorizedGN, Does.Contain("`v0.6.1`'s library pull request alone (`v0.6.1-plan.md` §The pull requests, in order: step 2), with its tests, record §GN, checks, merge, post-merge check and cleanup; then stop.")
                .And.Contain("Not authorized and not begun: the adapters and their presentation (the web UI, the interactive console, the desktop GUI), a Dockerfile, workflow, README, guide, example or site change, an image build, a candidate, a dispatch, a rerun, a tag, a release, a publication")
                .And.Contain("a change of `campertron-unraid`, of the Unraid server, of the portal or of the GitHub App, a submission, a forum post"));
            Assert.That(MovedGO("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report, then the separate approval of the Campertron pull request for the adapters, the container metadata and the documentation, the one next step (`v0.6.1-plan.md` §The pull requests, in order: step 3);"));
            // the same at §GM, as the current state said it until the library pull request (moved to §GN): D188's records only, the
            // library pull request next
            string PositionGM = MovedGN("Roadmap position: authorized now and next");
            Assert.That(PositionGM, Does.Contain("D188, record §GM, the approved amendments of ER-49 to ER-51 and of D148, D154 and D187 as text, `v0.6.1-plan.md`, the corrected `unraid-ca-plan.md`, their tests, and this pull request with its checks, merge, post-merge check and cleanup; then stop.")
                .And.Contain("Not authorized and not begun: the implementation (the library, the web UI, the console, the desktop GUI), a Dockerfile, workflow, README, guide, example or site change, an image build, a candidate")
                .And.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report, then the separate approval of the Campertron library pull request, the one next step (`v0.6.1-plan.md` §The pull requests, in order);"));
            // the same at §GL, as the current state said it until D188 (moved to §GM): the audit's records only, the template
            // repository's creation next
            string PositionGL = MovedGM("Roadmap position: authorized now and next");
            Assert.That(PositionGL, Does.Contain("the audit's records, D187's scope and decisions (`unraid-ca-plan.md`), PR #235's completion (§GK, §GL), and this pull request with its checks, merge, post-merge check and cleanup; then stop.")
                .And.Contain("the template repository, an Unraid template or icon asset, an image pull or container run, any test phase")
                .And.Contain("a product, README, site, release or workflow change, a dispatch, a rerun, a hosted setting or ruleset, `v0.7.0` or later work and an announcement")
                .And.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report, then the separate approval to create the public repository `ShaunAnthonyHathaway/campertron-unraid` from the official starter;"));
            // the same at §GJ, as the current state said it until the Unraid milestone's records (moved to §GL): the site's update,
            // its records and its one normal deployment, then the Unraid milestone only with its own approval
            string PositionGJ = MovedGL("Roadmap position: authorized now and next");
            Assert.That(PositionGJ, Does.Contain("the site's update for `v0.6.0` (its current release and its copy of `ss18`), its tests and records with PR #234's completion (§GI, §GJ), and this pull request with its checks, merge, post-merge check, the one Pages deployment its merge starts, the live site's check and cleanup; then stop.")
                .And.Contain("the Unraid milestone's work or submission, Cloudflare or DNS, a hosted setting and an announcement are not authorized and not begun.")
                .And.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report, with its deployment's record owed to the next record. Then the Unraid Community Applications milestone (D184): it starts only after that review and the maintainer's explicit approval of its start."));
            // the same at §GH, as the current state said it until the site's update (moved to §GJ): the README's publication-time
            // edits, their tests and records only, then the site's update with its own approval
            string PositionGH = MovedGJ("Roadmap position: `v0.6.0`'s publication, authorized now and next");
            Match AuthorizedGH = Regex.Match(PositionGH, @"^- Authorized now \([^\n]*(?:\n  [^\n]*)*", RegexOptions.Multiline);
            Assert.That(AuthorizedGH.Success, Is.True);
            Assert.That(AuthorizedGH.Value, Does.Contain("`v0.6.0`'s README publication-time edits (its note, its Docker command's tag, the published-version example of two guides and the screenshot `ss18`), their tests and records, the removal of local candidate state no record needs, and this pull request with its checks, merge, post-merge check and cleanup (§GH); then stop."));
            string NotAuthorizedGH = DocumentationTests.Sentences(AuthorizedGH.Value).Single(S => S.StartsWith("A dispatch, a rerun, a product or workflow change", StringComparison.Ordinal));
            Assert.That(NotAuthorizedGH, Does.Contain("a tag, a release, an asset, GHCR or a package's change by hand").And.Contain("a site or Pages update")
                .And.Contain("the Unraid milestone's work or submission").And.Contain("Cloudflare or DNS, a hosted setting and an announcement").And.EndWith("are not authorized and not begun.")
                .And.Not.Contain("README"));
            Assert.That(PositionGH, Does.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report. Then, with its own approval: the site's update for `v0.6.0` (D87, D170; it refreshes the site's copy of `ss18`). Then the Unraid Community Applications milestone (D184): it starts only once this pull request's records are complete and the site's update is done or explicitly deferred.")
                .And.Contain("Release run #236 published release 474459389 at its attempt 2, after its first attempt's native osx-arm64 smoke test was never given a hosted runner (nothing was published then)."));
            // the same at §GG, as the current state said it until the README's edits (moved to §GH): the publication's recovery,
            // its verification and its records only, then the README's edits and the site's update, each with its own approval
            string PositionGG = MovedGH("Roadmap position: authorized now and next");
            Match AuthorizedGG = Regex.Match(PositionGG, @"^- Authorized now \([^\n]*(?:\n  [^\n]*)*", RegexOptions.Multiline);
            Assert.That(AuthorizedGG.Success, Is.True);
            Assert.That(AuthorizedGG.Value, Does.Contain("`v0.6.0`'s publication recovery by sequential failed-job reruns of Release run #236 until the first success (one used, attempt 2), its verification and this records pull request with its checks, merge, post-merge check and cleanup (§GG); then stop."));
            string NotAuthorizedGG = DocumentationTests.Sentences(AuthorizedGG.Value).Single(S => S.StartsWith("A dispatch, a further rerun", StringComparison.Ordinal));
            Assert.That(NotAuthorizedGG, Does.Contain("a tag, a release, an asset, GHCR or a package's change by hand").And.Contain("the README's publication-time edits").And.Contain("a site or Pages update")
                .And.Contain("the Unraid milestone's work or submission").And.Contain("Cloudflare or DNS, a hosted setting and an announcement").And.EndWith("are not authorized and not begun."));
            Assert.That(PositionGG, Does.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report. Then, each with its own approval and in `v0.6.0-candidate-testing.md`'s order: the README's publication-time edits, then the site's update (D87, D170). Then the Unraid Community Applications milestone (D184): it starts only once `v0.6.0`'s records and the README's edits are complete and the site's update is done or explicitly deferred.")
                .And.Contain("The public announcement stays deferred (no version assigned, D169)."));
            // (since §GO the published versions are one bullet; v0.6.0's own bullet is in §GO, its run in §Latest release)
            // (until §HB, moved unchanged there; since §HB `v0.6.1` beside them)
            Assert.That(MovedHB("Roadmap position: the published versions"), Does.Contain("`v0.5.0` (2026-12-06, §FY) and `v0.6.0` (2026-12-08, §GG) are published, and the campertron.com landing page (D76) is COMPLETE**"));
            Assert.That(MovedHQ("Roadmap position: the published versions"), Does.Contain("`v0.6.0` (2026-12-08, §GG) and `v0.6.1` (2026-12-12, §HB) are published, and the campertron.com landing page (D76) is COMPLETE**"), "from §HB until §HQ");
            // (from §HQ until §IJ "`v0.6.1` (2026-12-12, §HB) and `v0.7.0` (2026-12-15, §HQ) are published"; since §IJ `v0.7.1` too)
            Assert.That(MovedIJ("Roadmap position: the published versions"), Does.Contain("`v0.6.1` (2026-12-12, §HB) and `v0.7.0` (2026-12-15, §HQ) are published, and the campertron.com landing page (D76) is COMPLETE**"));
            Assert.That(Position, Does.Contain("`v0.7.0` (2026-12-15, §HQ) and `v0.7.1` (2026-12-22, §IJ) are published, and the campertron.com landing page (D76) is COMPLETE**")
                .And.Not.Contain("Parity Sync is in work"));
            Assert.That(MovedGO("Roadmap position: `v0.6.0` is published"), Does.StartWith("- **`v0.6.0` is published** (2026-12-08, §GG; D180 to D186)").And.Contain("Release run #236 published release 474459389 at its attempt 2"));
            // (until §HB, which moved both sections at `v0.6.1`'s publication)
            Assert.That(MovedHB("Latest release"), Does.Contain("Release run #236 (48177454681) published it at its attempt 2"));
            Assert.That(MovedHB("Release blockers"), Does.Contain("- No release blocker is open: `v0.6.0` is published (§GG). Its candidate #234 (D185, §GE) passed the maintainer's personal tests and was accepted (D186, §GF), not waived;"));
            // the same, before the publication, as the current state said it until then (moved to §GG): only v0.6.0's notes fragment
            // (D186) was authorized, with the candidate's acceptance and the console guide's correction (before it the candidate,
            // D185, §GE; v0.6.0's PR 4, §GD; PR 3, §GC; PR 2, §GB; PR 1, tests and records only, §GA; the site's update for v0.5.0,
            // §FZ; the post-publication records, §FY)
            string PositionThen = Moved("Roadmap position: `v0.6.0`'s position");
            Match AuthorizedThen = Regex.Match(PositionThen, @"^- Authorized now \([^\n]*(?:\n  [^\n]*)*", RegexOptions.Multiline);
            Assert.That(AuthorizedThen.Success, Is.True);
            Assert.That(AuthorizedThen.Value, Does.Contain("`v0.6.0`'s notes fragment only (D186, §GF): the candidate's acceptance recorded, `.github/release-notes/v0.6.0.md`, the console guide's correction of its lists of campgrounds, PR #231's completion, this records pull request with its checks, merge, post-merge check and cleanup; then stop.")
                .And.Not.Contain("PR 4 only"));
            string Granted = DocumentationTests.Sentences(AuthorizedThen.Value).Single(S => S.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Granted, Does.Not.Contain("pre-tag").And.Not.Contain("dispatch").And.Not.Contain("tag `").And.Not.Contain("publication"), "the fragment only; no later release step");
            string NotAuthorizedThen = DocumentationTests.Sentences(AuthorizedThen.Value).Single(S => S.StartsWith("A dispatch, a rerun, the pre-tag dry run", StringComparison.Ordinal));
            Assert.That(NotAuthorizedThen, Does.Contain("a tag, a release, GHCR or a package's publication, a publication or its recovery").And.Contain("a site or Pages update")
                .And.Contain("the README's publication-time edits").And.Contain("the Unraid milestone's work or submission").And.Contain("Cloudflare or DNS, a hosted setting and an announcement")
                .And.EndWith("are not authorized and not begun."));
            Assert.That(PositionThen, Does.Contain("Its candidate, Release dry run #234 (D185, §GE), passed its automated validation and the maintainer's personal tests and is accepted (D186, §GF); its curated notes fragment is `.github/release-notes/v0.6.0.md` (D186). No tag or release of it exists.")
                .And.Contain("Next: Microsoft 365 Copilot's review of this pull request's report, then the pre-tag dry run on the release's commit, with its own approval (`v0.6.0-candidate-testing.md` G7)."));
            Assert.That(Moved("Release blockers"), Does.Contain("`v0.6.0`'s candidate #234 (D185, §GE) passed the maintainer's personal tests and is accepted (D186, §GF), not waived; no candidate blocker is open."));
            // TD-87 (§GB, §GC): Release dry run #228 failed in a monitoring test's own observation of the controller and was
            // not rerun; the two controller tests were corrected by PR #228 and the three host tests by this pull request, so
            // all five wait for the controller's Ending; no product code changed for it; resolved once PR #229's first
            // automatic checks had passed (CI #533, Release dry run #230), its record in the history file since then
            string Debt87 = Read("docs", "ai-context", "technical-debt.md");
            Assert.That((Cells(Debt87, "TD-87")[3], Cells(Debt87, "TD-87")[4], Cells(Debt87, "TD-87")[5]), Is.EqualTo(("resolved", "—", "no")));
            Assert.That(Cells(Debt87, "TD-87")[2], Does.StartWith("resolved (§GC, 2026-12-08; tests only): all five tests of that window wait, bounded, for the controller's Ending")
                .And.Contain("the two controller tests by PR #228 and the three host tests by PR #229 (D182)").And.Contain("no assertion, bound or product code changed")
                .And.Contain("PR #229's required checks passed (CI #533, 48061694225 and Release dry run #230, 48061694138, both automatic, attempt 1)").And.Contain("not TD-79"));
            Assert.That(Cells(Debt87, "TD-87")[8], Is.EqualTo("[TD-87](history/technical-debt.md#td-87)"));
            Assert.That(Debt87, Does.Not.Contain("\n### TD-87\n").And.Not.Contain("\n### TD-78\n")
                .And.Contain("Resolved or closed items of this section: TD-87 (`history/technical-debt.md`).").And.Contain("Resolved or closed items of this section: TD-78 (`history/technical-debt.md`)."));
            string History87 = Read("docs", "ai-context", "history", "technical-debt.md");
            Assert.That(History87, Does.Contain("\n### TD-87\n").And.Contain("Release dry run #228 (47969424819, `pull_request`, attempt 1")
                .And.Contain("Its `Release verify` job (147151419487) failed").And.Contain("It was not rerun, by a person or by itself.")
                .And.Contain("**Not TD-79:**").And.Contain("**The three host tests' correction** [V] (`v0.6.0`'s PR 3, D182, record §GC")
                .And.Contain("all five tests of that window wait for the controller's Ending")
                .And.Contain("No `Thread.Sleep`, `Task.Delay`, fixed pause or longer bound").And.Contain("no product file changed for TD-87 at any time")
                .And.Contain("CI #531 (47981126716) and Release dry run #229 (47981126705), both automatic and at attempt 1, passed")
                .And.Contain("**Disposition:** resolved (§GC): corrected in all five tests, and PR #229's required checks passed"));
            // (since §GD the resolved item's own line is no open risk: it moved to that record, unchanged)
            // (since §HI the line is shorter, its full text moved unchanged to §HI with TD-78's resolution)
            Assert.That(Section(Current(), "Open risks"), Does.Contain("Linux x64 only; TD-77 open. The full text: §HI.").And.Not.Contain("TD-87"));
            Assert.That(MovedHI("Open risks: D160, D161 and phases 23c to 25, and `v0.6.0`"), Does.Contain("TD-77 open (TD-78 resolved, §GC)").And.Not.Contain("TD-87"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md"),
                Does.Contain("  > - **TD-87 (§GB, §GC; resolved):** five tests read the monitoring's view too early (Release dry run #228, not rerun); all five wait for the controller's Ending"));
            // the three host tests themselves: each waits for the controller's Ending, and none sleeps
            foreach ((string[] Path_, string Test_) in new[]
            {
                (new[] { "CampertronUnitTests", "function", "Interactive", "InteractiveMonitoringTests.cs" }, "TD81_AStartWhoseFirstCheckFailsAtOnce_IsShownStartedBeforeItsFailure_NeverAfterIt"),
                (new[] { "CampertronGUITests", "MonitoringTabTests.cs" }, "TD81_AStartWhoseFirstCheckFailsAtOnce_IsShownStartedBeforeItsFailure_NeverAfterIt"),
                (new[] { "CampertronWebTests", "MonitoringPageTests.cs" }, "TD81_AStartWhoseFirstCheckFailsAtOnce_WritesTheStartsLineBeforeTheFailures_AndTheFailureLast"),
            })
            {
                string Source = Read(Path_);
                int At = Source.IndexOf("public void " + Test_ + "(", StringComparison.Ordinal);
                if (At < 0)
                {
                    At = Source.IndexOf(" " + Test_ + "(", StringComparison.Ordinal);
                }
                Assert.That(At, Is.GreaterThan(0), Test_);
                int End = Source.IndexOf("\n        }\n", At, StringComparison.Ordinal);
                string Body = Source.Substring(At, End - At);
                Assert.That(Body, Does.Contain("Busy == MonitoringControlBusy.Ending").And.Not.Contain("Thread.Sleep").And.Not.Contain("Task.Delay"), Path_[^1] + ": " + Test_);
            }
            // PR #228's first checks stay recorded where they were written, and its completion is §GC's, in the new file
            string Record87 = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Assert.That(Record87, Does.Contain("**The first push's checks, Release dry run #228's failure and TD-87's correction** [V]")
                .And.Contain("`825ea6df136a2e6e3f9e2f4e3cec68efbb3bb3a3`, tree `c4a3fcd4f44b0eff5e40bf95cc4d82f8704043d7`")
                .And.Contain("Its nine other jobs were skipped: it packaged nothing and ran no native or emulated smoke test.")
                .And.Contain("Release dry run #228 was not rerun, by a person or by itself, and nothing was dispatched."));
            string RecordGc = Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md");
            Assert.That(RecordGc, Does.Contain("\n### GC. PR #228's completion, and `v0.6.0`'s PR 3: settings, wording and interactive-console parity (D182)\n")
                .And.Contain("**PR #228's completion** [V]").And.Contain("tested merge `9ae80408f7e5272d59cb646f838fad6dbddbcc1e`, tree `367730d774a3aa6e6fe84c853915844759da98e8`")
                .And.Contain("CI #531 (47981126716, `pull_request`, attempt 1) passed both jobs").And.Contain("Release dry run #229 (47981126705, `pull_request`, attempt 1")
                .And.Contain("a merge commit, `36244183d572a5cc5e68a6efcef0d2b74b87c3bc`").And.Contain("Post-merge CI #532 (47983019643, `push`, attempt 1) passed both jobs")
                .And.Contain("It was never rerun, by a person or by itself.").And.Contain("No manual dispatch, no rerun, no candidate, no tag, no release, no publication, no deployment"));
            // every sentence PS-06 and PS-01 changed is recorded with its former and its new text
            Assert.That(Regex.Matches(RecordGc, @"\n  \d{1,2}\. `[^\n]*Former: [^\n]*New: ").Count, Is.EqualTo(20), "the twenty sentences, each with its former and new text");
            // TD-78 (PS-04): resolved by this pull request, once its first automatic checks had passed
            Assert.That((Cells(Debt87, "TD-78")[3], Cells(Debt87, "TD-78")[5]), Is.EqualTo(("resolved", "no")));
            Assert.That(Cells(Debt87, "TD-78")[2], Does.StartWith("resolved (§GC, D182, 2026-12-08; PR #229; D180's D-B)").And.Contain("never a value")
                .And.Contain("PR #229's required checks passed (CI #533, 48061694225 and Release dry run #230, 48061694138, both automatic, attempt 1)"));
            Assert.That(History87, Does.Contain("\n### TD-78\n").And.Contain("RESOLVED (D182, §GC, 2026-12-08).").And.Contain("**The correction** [V] (`v0.6.0`'s PR 3, D182, 2026-12-08; D180's D-B, option (a); record §GC)"));
            Assert.That(RecordGc, Does.Contain("**The first push's checks, and TD-87's and TD-78's resolution** [V]")
                .And.Contain("Its tested merge: `427bd1886215c211a2de1592830bc9e229d01459`, tree `ccd790ce87697491c9f0fbda761e88cae21fc9a7`.")
                .And.Contain("CI #533 (48061694225, `pull_request`, attempt 1").And.Contain("Release dry run #230 (48061694138, `pull_request`, attempt 1")
                .And.Contain("nothing was dispatched or rerun, and TD-79 did not occur."));
            // (since §GF what the fragment's authorization does not cover is read above, with the next steps after its review)
            Assert.That(PositionThen, Does.Contain("Then, each with its own approval and in that file's order: the tag and the publication, then the publication's records, the README's edits and the site's update (D87); after `v0.6.0`, the Unraid Community Applications milestone (D184).")
                .And.Contain("The public announcement stays deferred (no version assigned, D169)."));
            // v0.6.0 was in work from D180 to its publication: its plan says what PR 1 was and what PR 2, PR 3 and PR 4 changed;
            // D183 is its last decision of the work and D184 the roadmap's
            Assert.That(PositionThen, Does.Contain("**`v0.6.0` Parity Sync is in work** (D180, 2026-12-07; `v0.6.0-plan.md`)")
                .And.Contain("PR 1 (PR #227, §GA) is tests and records only").And.Contain("no product behavior changed and no production seam was added.")
                .And.Contain("PR 2 (PR #228, D181, §GB; ER-52) corrects PS-02, PS-03 and PS-05 and keeps PS-01's behavior")
                .And.Contain("PR 3 (PR #229, D182, §GC; ER-53) corrects PS-04, PS-06, PS-08 (as D181 decided it), PS-09, PS-11 and PS-14 and makes PS-01's words true")
                .And.Contain("PR 4 (PR #230, D183, D184, §GD) adds PS-16's evidence").And.Contain("No tag or release of it exists."));
            string Plan = Read("docs", "ai-context", "v0.6.0-plan.md");
            Assert.That(Plan, Does.Contain("**No `V060-BLOCKER`:**")
                .And.Contain("- **PS-08 (D181), for PR 3, not implemented by PR 2:** the interactive console must stop applying its blanket trim to settings text answers before passing them to the shared settings form")
                .And.Contain("1. **PR 1, characterization and the cross-interface foundation** (tests and records only; D180, record §GA)")
                .And.Contain("2. **PR 2, monitoring and lifecycle parity** (D181, record §GB)").And.Contain("\n## What PR 2 changed\n")
                .And.Contain("3. **PR 3, settings, notification and wording parity** (D182, record §GC)").And.Contain("\n## What PR 3 changed\n")
                .And.Contain("4. **PR 4, evidence, documents and readiness** (D183, D184, record §GD): PS-16, PS-17, the version's parity record, the notes' draft and the candidate's plan.")
                .And.Contain("- **Left for PR 4:**").And.Contain("\n## What PR 4 changed\n"));
            // PR 3 ended the console's blanket trim of a settings form's text answers, and nothing beyond it (D181 (7))
            Assert.That(Plan, Does.Not.Contain("PS-08 is characterization only")
                .And.Contain("D181 decided it and PR 3 corrected it within that limit: the interactive console's blanket trim of a settings form's text answers, nothing beyond."));
            foreach (string Decision in new[] { "- **D-A (PS-01, PS-02), option (a):**", "- **D-B (PS-04, TD-78), option (a):**", "- **D-C (PS-06), option (b):**" })
            {
                Assert.That(Plan, Does.Contain("\n" + Decision), Decision);
            }
            // PR 4's findings are done as evidence and documents; a draft and a plan of v0.6.0 exist, and since D186 its notes
            // fragment and no other file of a later version (V060ReadinessTests reads the draft, the fragment, the plan, the parity
            // record and the readiness assessment)
            Assert.That(Plan, Does.Contain("| `V060-TEST` | PR 4, the identified ones only: **done** (D183, §GD;").And.Contain("| `V060-DOC` | PR 4: **done** (D183, §GD;"));
            // (since D190 also v0.6.1's fragment, a patch release's; since D201 v0.7.0's too; since D210 v0.7.1's, and still none of a later version)
            Assert.That(Directory.GetFiles(DocumentationTests.Repo(".github", "release-notes")).Select(Path.GetFileName).Where(N => Regex.IsMatch(N!, @"^v0\.([6-9]|\d{2,})\.")).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "v0.6.0.md", "v0.6.1.md", "v0.7.0.md", "v0.7.1.md", "v0.7.2.md" }), "since D216 v0.7.2's too");
            Assert.That(Directory.GetFiles(DocumentationTests.Repo("docs", "ai-context")).Select(Path.GetFileName).Where(N => Regex.IsMatch(N!, @"^v0\.6\.0-")).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "v0.6.0-candidate-testing.md", "v0.6.0-parity-record.md", "v0.6.0-plan.md", "v0.6.0-readiness.md", "v0.6.0-release-notes-draft.md" }));
            string Decisions = Read("docs", "ai-context", "decisions.md");
            Assert.That(Decisions, Does.Contain("| D180 | `v0.6.0`'s Parity Sync audit accepted, its three decisions answered and its scope locked")
                .And.Contain("| D181 | `v0.6.0`'s PR 2, monitoring and lifecycle parity, and PS-08 decided for PR 3").And.Contain("[D181](history/decision-log-d181.md#d181)")
                .And.Contain("| D182 | `v0.6.0`'s PR 3, settings, wording and interactive-console parity").And.Contain("[D182](history/decision-log-d181.md#d182)")
                .And.Contain("| D183 | `v0.6.0`'s PR 4, the final parity evidence, the documents and the readiness preparation").And.Contain("[D183](history/decision-log-d181.md#d183)")
                .And.Contain("| D184 | The Unraid Community Applications milestone comes immediately after `v0.6.0`, before `v0.7.0`").And.Contain("[D184](history/decision-log-d181.md#d184)")
                .And.Contain("| D185 | `v0.6.0`'s candidate created").And.Contain("[D185](history/decision-log-d181.md#d185)")
                .And.Contain("| D186 | `v0.6.0`'s candidate #234 accepted after the maintainer's personal tests, its curated notes fragment and the console guide's correction").And.Contain("[D186](history/decision-log-d181.md#d186)")
                .And.Contain("| D187 | The Unraid Community Applications milestone's read-only audit accepted, its scope locked and its eight decisions taken").And.Contain("[D187](history/decision-log-d181.md#d187)")
                .And.Contain("| D188 | Container-aware Beam approved as the patch release `v0.6.1`, its scope locked").And.Contain("[D188](history/decision-log-d181.md#d188)")
                .And.Contain("| D189 | `v0.6.1`'s Send settings by Beam asks \"Where is the receiving Campertron?\"").And.Contain("[D189](history/decision-log-d181.md#d189)")
                .And.Contain("| D190 | `v0.6.1`'s candidate #242 accepted").And.Contain("[D190](history/decision-log-d181.md#d190)")
                .And.Contain("| D191 | The interactive console shows one current screen").And.Contain("[D191](history/decision-log-d181.md#d191)")
                .And.Contain("| D192 | The desktop GUI's and the web UI's words say what a setting does").And.Contain("[D192](history/decision-log-d181.md#d192)")
                .And.Contain("| D193 | `v0.6.1`'s candidate #245 accepted after the maintainer's personal tests, and the pre-tag dry run authorized").And.Contain("[D193](history/decision-log-d181.md#d193)")
                .And.Contain("| D194 | The Unraid template's Beam port is optional").And.Contain("[D194](history/decision-log-d181.md#d194)")
                .And.Contain("| D195 | `v0.7.0`, the desktop-managed web interface: the audit accepted, seven decisions approved with the review's refinements, the scope locked").And.Contain("[D195](history/decision-log-d181.md#d195)")
                .And.Not.Contain("| D217 |"),
                "D183 and D184, since §GE D185, since §GF D186, since §GL D187, since §GM D188, since §GQ D189, since §GT D190, since §GU D191, since §GV D192, since §HA D193, since §HF D194, since §HG D195, and no decision after them");
            // and nothing a user reads, nor the site, announces the release or names its internal name; since the README's edits
            // (§GH) a user's text names v0.6.0 only as the published release (V060ReadinessTests reads where), and since its own
            // update (§GJ) the site too, in its four places only (WebsiteTests reads them); since §HT the site names 0.7.0 there,
            // since §IL 0.7.1
            List<string> Announced = Matches(UserTexts().Where(T => !T.Name.StartsWith(".github/", StringComparison.Ordinal)).Concat(SiteTexts()),
                @"\bannounc(e|es|ed|ing|ement)\b[^.\n]*\b(0\.[56]|release|version)\b|\bnow available\b|\bintroducing\b|\bwe('re| are) (excited|pleased|happy)\b|\bParity Sync\b");
            Assert.That(Announced, Is.Empty, string.Join("\n", Announced));
            // (the icon's drawing has an opacity of 0.7)
            List<string> Named = Matches(SiteTexts().Where(T => !T.Name.EndsWith(".svg", StringComparison.Ordinal)), @"\bv?0\.[67](\.\d+)?\b");
            Assert.That(Named, Has.Count.EqualTo(7).And.All.Match(@"^site/index\.html: v?0\.7\.1$"), "the site names its release only in its page: four links and three labels");
        }

        // ---- v0.5.0's PR 2, bounded monitoring requests (D172, record §FP) ----

        // the cells of the one table row that begins with First
        private static string[] Cells(string Table, string First) =>
            Table.Split('\n').Single(L => L.StartsWith("| " + First + " |", StringComparison.Ordinal)).Split('|').Skip(1).Select(C => C.Trim()).ToArray();

        [Test]
        public void V050sPr2_IsRecordedAsWhatItCorrected_AndTheDeferredDecisionsStayDeferred()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            foreach (string Id in new[] { "SA-01", "SA-02", "SA-03", "SA-12" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Corrected by PR 2** (D172, §FP"), Id + " is PR 2's and corrected");
            }
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            // (SA-06 and SA-08 were PR 3's and are corrected since D173, SA-10 and SA-11 PR 4's since D174: the tests below)
            // (SA-09 was PR 5's and is corrected since D175: the last test of this group)
            string Points = Section(Plan, "Decision points");
            foreach (string Point in new[] { "V050-D1", "V050-D2" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Approved** for PR 2").And.EndWith("**Implemented** (D172, §FP)"), Point + " is implemented");
            }
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // (V050-D6 and V050-D7 are implemented since D173: the test below)
            // (V050-D8 is implemented since D175: the last test of this group)
            // no time is captured for a run or a check: D171 (6) stays open, and PR 2 says so of itself
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));
            Assert.That(Section(Plan, "Bounded monitoring requests (PR 2)"), Does.Contain("no time is captured for a check (D171 (6) stays open and not implemented)")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred").And.Contain("`Retry-After` is not read").And.Contain("none says what recreation.gov sends"));

            // the debt: the loops' and the blank ID's items resolved, their records in the history; the parser's open; what
            // is left of the loop a new, open item
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            string DebtHistory = Read("docs", "ai-context", "history", "technical-debt.md");
            foreach (string Item in new[] { "TD-09", "TD-59" })
            {
                string[] Row = Cells(Debt, Item);
                Assert.That((Row[2].StartsWith("resolved (§FP, D172", StringComparison.Ordinal), Row[3], Row[8]),
                    Is.EqualTo((true, "resolved", "[" + Item + "](history/technical-debt.md#" + Item.ToLowerInvariant() + ")")), Item + " is resolved in the index");
                Assert.That(Debt, Does.Not.Contain("\n### " + Item + "\n"), Item + "'s record moved to the history");
                Assert.That(Regex.Matches(DebtHistory, "\n### " + Item + "\n").Count, Is.EqualTo(1), Item + "'s record is in the history, once");
            }
            Assert.That(Cells(Debt, "TD-55")[3], Does.StartWith("open"), "the parser is unchanged");
            // (what PR 2 left of the loop, TD-82, was removed by PR 5: the last test of this group)

            // the record: PR #214's completion with its identities, and nothing of this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FP\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FP exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #214's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("e5b05b504bd13a863c29ae72e6f560c46ab3371c").And.Contain("bf0f8fbac9301de29ddbf61bf4da19d6b19710a9")
                .And.Contain("855eae9bf74f04534aa3188a0b837df2bcd614bc").And.Contain("c3a807bb74eee6600d4937de4dcf97d00096bdcf")
                .And.Contain("CI #500 (47557225205").And.Contain("Release dry run #211 (47557225186").And.Contain("CI #501 (47559345241")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #215\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FP cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FQ"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)"));

            // the current state: PR #214 and, since §FQ, PR #215 complete with their commits
            string Changes = ChangesSince040();
            Assert.That(Changes, Does.Contain("PR #214 (`e5b05b5`, merged as `855eae9`); §FO.").And.Contain("PR #215 (`1a56a84`, merged as `e15e1ba`); §FP."));
        }

        // ---- v0.5.0's PR 3, configuration and date normalization (D173, record §FQ) ----

        [Test]
        public void V050sPr3_IsRecordedAsWhatItCorrected_AndTheDeferredDecisionsStayDeferred()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            Assert.That(Cells(Findings, "SA-06")[4], Does.StartWith("**Corrected by PR 3** (D173, §FQ): a missing value or one below 1 is searched as 1"));
            // of SA-08 only what V050-D7 approved: the culture's reading stays for the other spellings, and the record says so
            Assert.That(Cells(Findings, "SA-08")[4], Does.StartWith("**Corrected by PR 3** (D173, §FQ), the approved part:").And.Contain("keeps the culture's reading (the compatibility fallback)"));
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            string Points = Section(Plan, "Decision points");
            foreach (string Point in new[] { "V050-D6", "V050-D7" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Approved** for PR 3").And.EndWith("**Implemented** (D173, §FQ)"), Point + " is implemented");
            }
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // what PR 3 says of itself: no file rewritten, an ISO date never handed on, no time captured, nothing deferred taken
            // up, the fallback not promised, TD-82 left alone
            string Section3 = Section(Plan, "Configuration and date normalization (PR 3)");
            Assert.That(Section3, Does.Contain("No file is rewritten, nothing is migrated and no other setting's default changed")
                .And.Contain("is no date and is never handed to another reading")
                .And.Contain("no time is captured for a run or a check (D171 (6) stays open and not implemented)")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred").And.Contain("none is promised").And.Contain("TD-82 is untouched"));
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));
            // the validation's sentence is written once in the code, and the records quote it as it is
            Assert.That(Section3, Does.Contain("\"" + CampertronLibrary.function.Base.ConfigValidation.ConsecutiveDaysBelowOneMessage + "\""));
            Assert.That(Read("docs", "ai-context", "business-rules-settings.md"), Does.Contain("\"" + CampertronLibrary.function.Base.ConfigValidation.ConsecutiveDaysBelowOneMessage + "\"")
                .And.Not.Contain("`DateNotIso`, `DateCultureDependent`"), "the settings rules say the sentence and list no code that no longer exists");

            // the debt: nothing closed or opened by PR 3 (TD-82, open then, is PR 5's: the last test of this group)
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Cells(Debt, "TD-55")[3], Does.StartWith("open"));
            // (TD-83 is no item of PR 3: a web test's own race, found by CI #506 on PR 4's pull request and corrected by its own)
            Assert.That(Cells(Debt, "TD-83")[1], Does.Contain("`BrowserGuardTests`").And.Contain("CI #506"), "TD-83 is the web suite's test, no item of PR 3");

            // the record: PR #215's completion with its full identities, and nothing of this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FQ\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FQ exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #215's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("1a56a84fae19e398c01d5f029cf9f33f86d0ea18").And.Contain("08c72148176be737dffde7343549f71f98e49269")
                .And.Contain("e15e1bab29b19b5f14d140830ea2b22a11b06590").And.Contain("c2d1f93e84a29bf5fd5be14bcbcdd4852749a691")
                .And.Contain("CI #502 (47572877934").And.Contain("Release dry run #212 (47572877888").And.Contain("CI #503 (47574536130")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #216\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FQ cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FR"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)").And.Contain("no native Windows or macOS run"));

            // the current state: PR #215 and, since §FR, PR #216 complete with their commits
            string Changes = ChangesSince040();
            Assert.That(Changes, Does.Contain("PR #215 (`1a56a84`, merged as `e15e1ba`); §FP.").And.Contain("PR #216 (`0fd8c79`, merged as `9d61158`); §FQ."));

            // the two user documents say the behavior in a user's words, name no unpublished version and no internal name
            // (DocumentationTests reads every guide for those)
            string Searches = Read("docs", "searches.md"), Examples = Read("examples", "0.1", "README.md");
            Assert.That(Searches, Does.Contain("Written that way a date is the same day on every computer.").And.Contain("is searched as 1. A warning says so, and the file is not changed."));
            Assert.That(Examples, Does.Contain("written that way a date is the same day on every computer").And.Contain("A file without it, or with a number below `1`, is searched as `1`.")
                .And.Not.Contain("Campertron reads these dates with your computer's regional settings"), "the examples page no longer says every date follows the regional settings");
        }

        // ---- v0.5.0's PR 4, local search-processing efficiency (D174, record §FR) ----

        [Test]
        public void V050sPr4_IsRecordedAsWhatItCorrected_AndNothingElseIsTakenUp()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            Assert.That(Cells(Findings, "SA-10")[4], Does.StartWith("**Corrected by PR 4** (D174, §FR): a campsite's two files are read at most once for a run or a check"));
            Assert.That(Cells(Findings, "SA-11")[4], Does.StartWith("**Corrected by PR 4** (D174, §FR): a campsite's hits are indexed by night once"));
            // (the warning for campsites the campground data lacks was PR 5's: the next test); what is deferred stays deferred
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            string Points = Section(Plan, "Decision points");
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // what PR 4 says of itself: the behavior preserved, nothing kept between checks, no time captured, nothing
            // deferred taken up, the cache's race and the unbounded loop left alone, no size promised
            string Section4 = Section(Plan, "Local search-processing efficiency (PR 4)");
            Assert.That(Section4, Does.Contain("nothing it finds, shows, sends or records").And.Contain("no cache across checks")
                .And.Contain("no time is captured for a run or a check (D171 (6) stays open and not implemented)")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred").And.Contain("TD-54 and TD-82 are untouched").And.Contain("no supported size is stated"));
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));
            // the harness gained lines and lost none
            Assert.That(Section(Plan, "The output-equivalence harness (PR 1, for PR 4)"), Does.Contain("(24 lines)").And.Contain("and replaced none"));

            // the debt: nothing closed or opened by PR 4 (TD-82, open then, is PR 5's: the next test)
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Cells(Debt, "TD-54")[3], Does.StartWith("open"));
            // (TD-83 is no item of PR 4: a web test's own race that CI #506 met on this pull request's first head, corrected by
            // its own tests-only pull request and resolved; its record is in the history)
            Assert.That((Cells(Debt, "TD-83")[3], Debt.Contains("\n### TD-83\n", StringComparison.Ordinal)), Is.EqualTo(("resolved", false)));
            Assert.That(Read("docs", "ai-context", "history", "technical-debt.md"), Does.Contain("\n### TD-83\n").And.Contain("**Not TD-79:**").And.Contain("CI #506 was never rerun"));
            // (nor is TD-84: D177's, the new search's number of people, found later by the personal test of candidate #217)
            Assert.That(Cells(Debt, "TD-84")[7], Does.Contain("D177"), "PR 4 records no new item");
            // (nor TD-85: D178's, the new search's window, found later by the personal test of candidate #219)
            Assert.That(Cells(Debt, "TD-85")[7], Does.Contain("D178"), "PR 4 records no new item");
            // (nor TD-86: §FW's, the Windows web smoke test's job object, found by Release dry run #221)
            Assert.That(Cells(Debt, "TD-86")[7], Does.Contain("§FW"), "PR 4 records no new item");
            // (nor TD-87: §GB's, tests of the monitoring's held watcher that read the controller too early, found by Release dry
            // run #228 on v0.6.0's PR 2)
            Assert.That(Cells(Debt, "TD-87")[7], Does.Contain("§GB"), "PR 4 records no new item");
            // (nor TD-88: §GS's, a Windows Beam test helper's race, found by PR #242's post-merge CI #563)
            Assert.That(Cells(Debt, "TD-88")[7], Does.Contain("§GS"), "PR 4 records no new item");
            // (nor TD-89: §GW's, a browser-guard test's NetLog cut in its end, found by Release dry run #244)
            Assert.That(Cells(Debt, "TD-89")[7], Does.Contain("§GW"), "PR 4 records no new item");
            // (nor TD-90: §GY's, a Beam listener test's refusal asserted before the cap's close, found by PR #248's post-merge CI #576)
            Assert.That(Cells(Debt, "TD-90")[7], Does.Contain("§GY"), "PR 4 records no new item");
            Assert.That(Debt, Does.Not.Contain("| TD-103 |"), "PR 4 records no new item");

            // the record: PR #216's completion with its full identities, and nothing of this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FR\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FR exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #216's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("0fd8c798c38a9d5cf71bd4b83152663734ba2094").And.Contain("008520b136ec328df4299e9edda01c64572be981")
                .And.Contain("9d61158808cc3c298cb2975b60adb7a71d163b4c").And.Contain("a8817d81d6c03be071495f7670459d1715790491")
                .And.Contain("CI #504 (47583404930").And.Contain("Release dry run #213 (47583404972").And.Contain("CI #505 (47584849850")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #217\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FR cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FS"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)").And.Contain("no native Windows or macOS run")
                .And.Contain("no supported size is stated"));

            // the stop at CI #506 and what followed: the failed run never rerun, the tests-only correction's completion with
            // its full identities, the branch brought up to date by a merge, the search's evidence reconfirmed
            Assert.That(Stated, Does.Contain("CI #506 (47593741020, `pull_request`, attempt 1) failed").And.Contain("CI #506 was never rerun").And.Contain("no occurrence of TD-79"));
            int Corrected = Array.FindIndex(Lines, L => L.StartsWith("**TD-83 and PR #218's completion** [V]", StringComparison.Ordinal));
            Assert.That(Corrected, Is.GreaterThan(0), "PR #218's completion is recorded");
            string Corrective = string.Join("\n", Lines.Skip(Corrected).TakeWhile((L, Index) => Index == 0 || !L.StartsWith("**", StringComparison.Ordinal)));
            Assert.That(Corrective, Does.Contain("2dc0bde47f6698d4e68618169b4edfd7b98a2a6a").And.Contain("c50d010be5f31e6f3c2ed7e82b800cd331055e0c")
                .And.Contain("18b21e2b7aab34d686ab8bec195299d474cacee2").And.Contain("b253b196fa803164e821834d8974ec3b2e8849b3")
                .And.Contain("f7231b29d64d0b3cbd937a5967c4f0a9c1e9eab6").And.Contain("CI #507 (47602249980").And.Contain("CI #508 (47603155712")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("**TD-83 is resolved**"));
            Assert.That(Stated, Does.Contain("no rebase, no force push").And.Contain("No code file conflicted").And.Contain("the 18 of PR 1 are in the file exactly as PR #214 wrote them"));

            // the correction of §FQ's sentence on the Windows job: a dated note in §FR that quotes the sentence, says what ran
            // where, takes nothing from the product's testing between two computers and claims no macOS; §FQ keeps its text
            // (DocumentationTests pins every record before §FR)
            const string Sentence = "Both new tests therefore also run natively on Windows in CI.";
            int At = Array.FindIndex(Lines, L => L.StartsWith("**A correction of §FQ** (2026-12-06 UTC; §FQ is a historical record and is not rewritten)", StringComparison.Ordinal));
            Assert.That(At, Is.GreaterThan(0), "the correction is dated and says §FQ is not rewritten");
            string Correction = string.Join("\n", Lines.Skip(At).TakeWhile((L, Index) => Index == 0 || !L.StartsWith("**", StringComparison.Ordinal)));
            Assert.That(Correction, Does.Contain("\"" + Sentence + "\"").And.Contain("the two new transfer and Beam tests among them")
                .And.Contain("ran and passed natively on Windows in CI #504's Windows job")
                .And.Contain("PR 3's new automated Beam search-text test ran on Linux only")
                .And.Contain("It takes nothing from the separately established testing of Beam as a product between a Linux and a Windows computer")
                .And.Contain("no macOS coverage is claimed"));
            Match Earlier = Regex.Match(Records, @"\n### FQ\. [^\n]*\n(.*?)(?=\n### FR\. )", RegexOptions.Singleline);
            Assert.That(Earlier.Success && Earlier.Groups[1].Value.Contains(Sentence, StringComparison.Ordinal), Is.True, "§FQ still says what it said");

            // the current state: PR #216 and PR #218 complete with their commits (PR #217's own completion is §FS's: the next test)
            string Changes = ChangesSince040();
            Assert.That(Changes, Does.Contain("PR #216 (`0fd8c79`, merged as `9d61158`); §FQ.").And.Contain("PR #218 (`c50d010`, merged as `f7231b2`); TD-83, §FR."));
            // (since §GG v0.5.0's seven risk lines are one; their former text moved to §GG)
            Assert.That(Moved("Open risks: `v0.5.0`'s seven lines"), Does.Contain("**The search's local work (D174, §FR):**").And.Contain("no supported size is stated and no timing promised"));
            Assert.That(V050RiskLine(), Does.Contain("the search's local work in a Debug build on one machine: no supported size is stated and no timing promised"));
        }

        // ---- v0.5.0's PR 5: the drift signal, scale validation, TD-82 and the readiness review (D175, record §FS) ----

        [Test]
        public void V050sPr5_IsRecordedAsWhatItCorrected_AndTheDeferredDecisionsStayDeferred()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            Assert.That(Cells(Findings, "SA-09")[4], Does.StartWith("**Corrected by PR 5** (D175, §FS): they are counted, each campsite once").And.Contain("they are still not shown"));
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            string Points = Section(Plan, "Decision points");
            Assert.That(Cells(Points, "V050-D8")[2], Does.StartWith("**Approved** for PR 5: a bounded counted warning.").And.EndWith("**Implemented** (D175, §FS)"));
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // what PR 5 says of itself: one sentence, nothing found, sent or recorded changed, nothing deferred taken up,
            // no size promised, no candidate
            string Section5 = Section(Plan, "Drift signal, scale validation and readiness (PR 5)");
            Assert.That(Section5, Does.Contain("Never a campsite's ID or other text of an answer").And.Contain("Never a `SearchIssue`, a search's state or the run's status")
                .And.Contain("no reference line replaced").And.Contain("Nothing refreshes by itself")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred and D171 (6) stays open and not implemented").And.Contain("TD-54 is untouched")
                .And.Contain("no generalized cache recovery").And.Contain("No supported size is stated").And.Contain("No candidate was created").And.Contain("nothing of `v0.6.0`"));
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));

            // the sentence is written once in the code, and the records quote it as it is
            string Three = CampertronLibrary.function.RecDotOrg.data.UnmatchedCampsiteWording.Text(new[] { new CampertronLibrary.function.RecDotOrg.data.UnmatchedCampground("0", 3) })!;
            Assert.That(Three, Is.EqualTo("3 campsites in recreation.gov's answers for campground 0 could not be matched to Campertron's campground data, so their availability is not shown. " +
                "Refreshing the campground data may add them."));
            string Fixed = Three.Substring(Three.IndexOf(" could not be matched", StringComparison.Ordinal));
            Assert.That(Section5, Does.Contain(Fixed));
            Assert.That(Read("docs", "ai-context", "business-rules.md"), Does.Contain(Fixed));
            // the guide says the words a user sees, and what to do
            string Trouble = Read("docs", "troubleshooting.md");
            Assert.That(Trouble, Does.Contain("could not be matched to Campertron's campground data").And.Contain("months were not checked"));

            // the debt: the request loop without bounds is removed and TD-82 resolved, its record in the history, once;
            // the cache's race, the parser and the campsites that are not shown stay open
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            string DebtHistory = Read("docs", "ai-context", "history", "technical-debt.md");
            string[] Row = Cells(Debt, "TD-82");
            Assert.That((Row[2].StartsWith("resolved (§FS, D175", StringComparison.Ordinal), Row[3], Row[8]), Is.EqualTo((true, "resolved", "[TD-82](history/technical-debt.md#td-82)")));
            Assert.That(Debt, Does.Not.Contain("\n### TD-82\n"), "TD-82's record moved to the history");
            Assert.That(Regex.Matches(DebtHistory, "\n### TD-82\n").Count, Is.EqualTo(1), "TD-82's record is in the history, once");
            foreach (string Open in new[] { "TD-50", "TD-54", "TD-55", "TD-79" })
            {
                Assert.That(Cells(Debt, Open)[3], Does.StartWith("open"), Open + " stays open");
            }
            // and the code agrees: nothing of the loop is left to call
            string Api = Read("CampertronLibrary", "function", "RecDotOrg", "api", "AvailabilityApi.cs");
            string Code = string.Join("\n", Api.Split('\n').Where(L => !L.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.That(Regex.Matches(Code, @"\b(GetWebApiData|DownloadText|ProductionDownload|HttpClient)\b|\bGetData\(").Select(M => M.Value), Is.Empty,
                "the loop's members and its HttpClient are gone from the code (a comment says what was there)");
            Assert.That(typeof(CampertronLibrary.function.RecDotOrg.api.AvailabilityApi).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Select(M => M.Name),
                Has.None.EqualTo("GetData").And.None.EqualTo("GetWebApiData").And.None.EqualTo("DownloadText"));

            // the record: PR #217's completion with its full identities, PR #218's as they were recorded, and nothing of
            // this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FS\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FS exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #217's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("28775b5b06c0eedde2bd4d0d4ebd4395ad5440eb").And.Contain("05e913da241869335541d4a751c2ba99491bf9ce")
                .And.Contain("31d6fe4437485ce820b07035d7f654eee8264c11").And.Contain("4d66d1d949d6cb4a0646464ae00b8e54bd383520")
                .And.Contain("CI #509 (47605575860").And.Contain("Release dry run #215 (47605575906").And.Contain("CI #510 (47606724109")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            string Other = Lines.Single(L => L.StartsWith("**PR #218's identities** [V]", StringComparison.Ordinal));
            Assert.That(Other, Does.Contain("c50d010be5f31e6f3c2ed7e82b800cd331055e0c").And.Contain("18b21e2b7aab34d686ab8bec195299d474cacee2")
                .And.Contain("f7231b29d64d0b3cbd937a5967c4f0a9c1e9eab6").And.Contain("b253b196fa803164e821834d8974ec3b2e8849b3")
                .And.Contain("CI #507 (47602249980").And.Contain("CI #508 (47603155712").And.Contain("no lettered record of its own"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #219\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FS cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FT"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)").And.Contain("no native Windows or macOS run")
                .And.Contain("no supported size is stated").And.Contain("No candidate was created").And.Contain("CI #506 was never rerun"));

            // the current state: PR #217 complete with its commits, PR #219 this state's, its merge owed to the next record
            string Changes = ChangesSince040();
            // (since D176 PR #219 is complete with its commits, recorded in §FT; since D177 PR #220 too, recorded in §FU; since
            // D178 PR #221 too, recorded in §FV; since §FW PR #222 too; since §FX PR #223 too, and PR #224's merge is owed to the next record)
            Assert.That(Changes, Does.Contain("PR #217 (`28775b5`, merged as `31d6fe4`); §FR.").And.Contain("PR #219 (`a6e1223`, merged as `85c9be4`); §FS.")
                .And.Contain("PR #220 (`c1fb060`, merged as `5d66fcc`); §FT.").And.Contain("PR #221 (`79097f6`, merged as `3f4b910`); §FU.")
                .And.Contain("PR #222 (`da0ef10`, merged as `bc64bde`); §FV.").And.Contain("PR #223 (`adcd62c`, merged as `818b4d4`); TD-86, §FW.")
                .And.Contain("PR #223's in §FX; PR #224's is owed to the next record."));
            Assert.That(Moved("Open risks: `v0.5.0`'s seven lines"), Does.Contain("**The campground-data warning (D175, §FS):**").And.Contain("still not shown (TD-50, #15 open)")
                .And.Contain("TD-82 is resolved (D175): the former loop is removed."));
            Assert.That(V050RiskLine(), Does.Contain("Campsites the campground data lacks are counted and said, still not shown (TD-50, #15 open).")
                .And.Contain("TD-82 is resolved (D175): the former loop is removed."));

            // since D176 the next record, §FT: PR #219's completion with its full identities, and the candidate, Release dry run
            // #217, created once and validated, its personal tests pending, nothing tagged, released or published
            Match Next = Regex.Match(Records, @"\n### FT\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Next.Success, Is.True, "the record §FT exists");
            string[] NextLines = Next.Groups[1].Value.Split('\n');
            string Pr219 = NextLines.Single(L => L.StartsWith("**PR #219's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr219, Does.Contain("a6e1223f274c4e93b0eee457d49e20fcf7d4a998").And.Contain("55731c269f7cba8e80b90e5c116a9409fc16cfbd")
                .And.Contain("85c9be4fc7dd82b29e6612a411ac86be29b5bee9").And.Contain("1c96a023e3d391257ca3b0c0c7216b1283f68b5f")
                .And.Contain("CI #511 (47640573509").And.Contain("Release dry run #216 (47640573572").And.Contain("CI #512 (47641991320")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string NextStated = string.Join("\n", NextLines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(NextStated, Does.Contain("Release dry run #217").And.Contain("47643867595").And.Contain("`0.0.0-dryrun.217`")
                .And.Contain("The maintainer's personal tests are pending").And.Contain("No final tag, release or publication of `v0.5.0` exists"));
            Assert.That(Regex.IsMatch(NextStated, @"PR #220\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FT cannot know its own pull request's checks or merge");
            Assert.That(NextLines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FU"));
        }

        // ---- v0.5.0's candidate #217 rejected and TD-84 corrected (D177, record §FU) ----

        // the maintainer's personal test of candidate #217 found TD-84: the records say the candidate was created and its
        // automated validation passed, that only that test was performed, that #217 is rejected and never tagged or published,
        // and that a replacement follows the correction's merge; §FU has PR #220's completion and claims nothing of PR #221's
        // own checks or merge; nothing of v0.5.0 is published
        [Test]
        public void V050sCandidate217_IsRejected_AndTd84sCorrection_IsRecordedAsWhatItChanged()
        {
            string Decisions = Read("docs", "ai-context", "decisions.md");
            string Row = Decisions.Split('\n').Single(L => L.StartsWith("| D177 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("gives every new blank search `totalHumans: 1`").And.Contain("read and searched as written, never rewritten")
                .And.Contain("Candidate #217 rejected for publication, its artifacts kept as evidence").And.Contain("[D177](history/decision-log-d132.md#d177)"));
            //(since D179 also D179, which refines D176 (5) for candidate #223)
            Assert.That(Decisions.Split('\n').Single(L => L.StartsWith("| D176 |", StringComparison.Ordinal)).Split('|')[5].Trim(), Does.StartWith("D177"));
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            //(open until PR #221's required checks passed; resolved since §FV, D178's record)
            Assert.That(Debt.Split('\n').Single(L => L.StartsWith("| TD-84 |", StringComparison.Ordinal)).Split('|')[4].Trim(), Is.EqualTo("resolved"), "resolved once PR #221's required checks passed (§FV)");

            string Current_ = Current();
            Assert.That(ChangesSince040(), Does.Contain("**TD-84's correction: a new search is for one person; candidate #217 rejected** (D177;")
                .And.Contain("nothing tagged or published): PR #221 (`79097f6`, merged as `3f4b910`); §FU."));
            //(since D178 TD-84 is resolved, since §FW TD-85 too, since §FX TD-86 too: V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved)
            Assert.That(Moved("Release blockers"), Does.Contain("Candidates #217 and #219 each failed the maintainer's personal test and are rejected (D177, D178)")
                .And.Contain("TD-84, TD-85 and TD-86 are resolved (§FV, §FW, §FX)."));
            Assert.That(Regex.Matches(Current_, @"personal tests? (of (candidate )?#217 )?(were |was |are |is )?(passed|accepted)", Loose).Select(M => M.Value), Is.Empty, "no personal test of #217 is claimed passed");

            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FU\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FU exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr220 = Lines.Single(L => L.StartsWith("**PR #220's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr220, Does.Contain("c1fb06096d1d3a1fdb5c2f8bddd00ab14481b3d7").And.Contain("7793bfea1403404dfa16f6bcdd64cc62c37eba39")
                .And.Contain("5d66fccff3c93e3a438f49dfebfdc4ae4780e545").And.Contain("3fa58e50ac78ec454b516a29c4551ecbf4e4f243")
                .And.Contain("CI #513 (47648327911").And.Contain("CI #514 (47649197493").And.Contain("attempt 1").And.Contain("no Release dry run").And.Contain("no Pages run"));
            string Personal = Lines.Single(L => L.StartsWith("**Candidate #217's personal test**", StringComparison.Ordinal));
            Assert.That(Personal, Does.Contain("its automated validation and local inspection passed").And.Contain("in the desktop GUI (the report names no platform)")
                .And.Contain("the search returned results only after People was set to 1 by hand"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("Only that test was performed and recorded; no item of CV01 to CV18 is claimed passed or failed."));
            Assert.That(Regex.IsMatch(Stated, @"PR #221\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FU cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FV"));
        }

        // ---- v0.5.0's candidate #219 rejected and TD-85 corrected (D178, record §FV) ----

        // the maintainer's personal test of candidate #219 found TD-85: the records say the candidate was created and its
        // automated validation passed, that only that test was performed, that #219 is rejected and never tagged or published,
        // and that another replacement follows the correction's merge; TD-84 is resolved by PR #221's checks; §FV starts a file
        // of its own, has PR #221's completion and claims nothing of PR #222's own checks or merge; nothing of v0.5.0 is published
        [Test]
        public void V050sCandidate219_IsRejected_AndTd85sCorrection_IsRecordedAsWhatItChanged()
        {
            string Decisions = Read("docs", "ai-context", "decisions.md");
            string Row = Decisions.Split('\n').Single(L => L.StartsWith("| D178 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("gives every new blank search `searchBy: DaysOut` with `searchValue: 1`").And.Contain("keeping `totalHumans: 1`")
                .And.Contain("read and searched as written under every `searchBy`, never rewritten").And.Contain("Candidate #219 rejected for publication, its artifacts kept as evidence")
                .And.Contain("[D178](history/decision-log-d132.md#d178)"));
            Assert.That(Decisions.Split('\n').Single(L => L.StartsWith("| D177 |", StringComparison.Ordinal)).Split('|')[5].Trim(), Is.EqualTo("D178"));
            Assert.That(Read("docs", "ai-context", "history", "decision-log-d132.md"), Does.Contain("\n### D178\n"));
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            //(open until PR #222's required checks passed; resolved since §FW, with its record moved to the history)
            Assert.That(Cells(Debt, "TD-85")[3].Trim(), Is.EqualTo("resolved"), "resolved once PR #222's required checks passed (§FW)");
            Assert.That(Cells(Debt, "TD-85")[5].Trim(), Is.EqualTo("no"));
            Assert.That(Debt, Does.Contain("Resolved or closed items of this section: TD-84 (`history/technical-debt.md`).").And.Not.Contain("\n### TD-84\n"));
            Assert.That(Read("docs", "ai-context", "history", "technical-debt.md"), Does.Contain("\n### TD-84\n"));

            string Current_ = Current();
            Assert.That(ChangesSince040(), Does.Contain("**TD-85's correction: a new search looks 1 day ahead; candidate #219 rejected** (D178;")
                .And.Contain("nothing tagged or published): PR #222 (`da0ef10`, merged as `bc64bde`); §FV."));
            //(since §FW TD-85 is resolved and TD-86 blocked the next candidate; since §FX TD-86 is resolved and candidate #223 is
            // accepted without the personal tests, D179: V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved)
            Assert.That(Moved("Release blockers"), Does.Contain("Candidates #217 and #219 each failed the maintainer's personal test and are rejected (D177, D178)")
                .And.Contain("TD-84, TD-85 and TD-86 are resolved (§FV, §FW, §FX)."));
            Assert.That(Regex.Matches(Current_, @"personal tests? (of (candidate )?#21[79] )?(were |was |are |is )?(passed|accepted)", Loose).Select(M => M.Value), Is.Empty, "no personal test of #217 or #219 is claimed passed");

            //§FV starts fv_v0.5.0.md: fp_v0.5.0.md neared its size recommendation with §FU
            Assert.That(Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md"), Does.Not.Contain("\n### FV. "));
            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FV\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FV exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr221 = Lines.Single(L => L.StartsWith("**PR #221's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr221, Does.Contain("79097f61a9696c700f999b8c3872303f2f1923d9").And.Contain("fbd798ff456fd86a0f29092d861da699367777b8")
                .And.Contain("3f4b91000e38a0ec8b76aec6b8fbe833fce18e5c").And.Contain("d224a2acc7e69a1d1dcea913dd028c59bfb7cb95")
                .And.Contain("CI #515 (47657423613").And.Contain("Release dry run #218 (47657423586").And.Contain("CI #516 (47659710342")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string Candidate = Lines.Single(L => L.StartsWith("**Candidate #219** [V]", StringComparison.Ordinal));
            Assert.That(Candidate, Does.Contain("47660654293").And.Contain("`0.0.0-dryrun.219`").And.Contain("28 succeeded").And.Contain("the two publication jobs were skipped"));
            string Personal = Lines.Single(L => L.StartsWith("**Candidate #219's personal test**", StringComparison.Ordinal));
            Assert.That(Personal, Does.Contain("automated validation and local inspection passed").And.Contain("in the desktop GUI")
                .And.Contain("`searchValue` 0").And.Contain("today is never matched"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("Only that test was performed and recorded; no item of CV01 to CV21 is claimed passed or failed."));
            Assert.That(Regex.IsMatch(Stated, @"automated validation[^.\n]*\bfailed\b", Loose), Is.False, "#219's automated validation is never said to have failed");
            Assert.That(Regex.IsMatch(Stated, @"PR #222\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FV cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FW"));
        }

        // ---- v0.5.0's Release dry run #221 failed and TD-86 corrected (record §FW) ----

        // D178 (4)'s one dispatch, Release dry run #221, failed in its win-x64 web smoke test: the records say what was seen and
        // what is not known (the process is not named and no cause is claimed), that #221 is no candidate and is never rerun,
        // that TD-85 is resolved by PR #222's checks and TD-86 blocks the next candidate; the harness waits, bounded, for a
        // process still ending and only on Windows; §FW has PR #222's completion and claims nothing of PR #223's own checks or
        // merge; nothing of v0.5.0 is published
        [Test]
        public void V050sRelease221_IsNoCandidate_AndTd86sCorrection_IsRecordedAsWhatItChanged()
        {
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            //(open until its checks and the next authorized Release dry run's win-x64 web smoke test passed; resolved since §FX,
            // with its record moved to the history: V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved)
            Assert.That(Cells(Debt, "TD-86")[2], Does.Contain("not TD-79").And.Contain("only an empty job passes"));
            Assert.That(Debt, Does.Contain("Resolved or closed items of this section: TD-85 (`history/technical-debt.md`).").And.Not.Contain("\n### TD-85\n"));
            Assert.That(Read("docs", "ai-context", "history", "technical-debt.md"), Does.Contain("\n### TD-85\n").And.Contain("resolved by §FW (2026-12-06 UTC; PR #222, D178)"));

            string Current_ = Current();
            Assert.That(ChangesSince040(), Does.Contain("**TD-86's correction: the Windows web smoke test's job object after a clean stop** (no decision;")
                .And.Contain("no candidate, nothing tagged or published): PR #223 (`adcd62c`, merged as `818b4d4`); TD-86, §FW."));
            Assert.That(Moved("Release blockers"), Does.Contain("Release dry run #221 failed and is no candidate (§FW)"));
            // (since §GD the resolved item's line is no open risk: it moved to that record, unchanged)
            Assert.That(Section(Current_, "Open risks"), Does.Not.Contain("TD-86"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md"),
                Does.Contain("  > - **TD-86 (resolved, §FX):** which process Release dry run #221's win-x64 job found after the web UI's clean stop is not known"));
            Assert.That(Regex.Matches(Current_, @"#221\b[^.\n]*\b(rerun|re-run)\b", Loose).Select(M => M.Value).Where(V => !V.Contains("never rerun", StringComparison.Ordinal)), Is.Empty, "#221 is never rerun");

            //the harness: a bounded wait by the monotonic clock, on Windows only, a stop by force after a failure
            string Harness = Read(".github", "release-policy", "web-smoke.py");
            Assert.That(Harness, Does.Contain("JOB_SETTLE_TIMEOUT, JOB_SETTLE_POLL = 2.0, 0.05\n").And.Contain("    clock = clock or time.monotonic\n")
                .And.Contain("        expect(not program.remaining_after_stop(paths), \"a process of the web UI remained after it stopped\")\n")
                .And.Contain("        if not WINDOWS or self.job is None:\n            return self.remaining()\n"));

            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FW\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FW exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr222 = Lines.Single(L => L.StartsWith("**PR #222's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr222, Does.Contain("da0ef1019f9f40844156697322d0762b38f0ff80").And.Contain("504e9c79a58b55fd2b1b542bcfae48bac06caaa5")
                .And.Contain("bc64bde803dc991dea63b4c23f233d1ae2ac1539").And.Contain("3fba55ff58c84a211d41dce310a57f64bcd7e2d6")
                .And.Contain("CI #517 (47671182322").And.Contain("Release dry run #220 (47671182365").And.Contain("CI #518 (47672969652")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string Run221 = Lines.Single(L => L.StartsWith("**Release dry run #221** [V]", StringComparison.Ordinal));
            Assert.That(Run221, Does.Contain("47674108109").And.Contain("`0.0.0-dryrun.221`").And.Contain("27 succeeded, 1 failed and the two publication jobs were skipped")
                .And.Contain("\"Smoke test win-x64 (native)\" (146163975201)"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("It was not rerun and no second dispatch was made").And.Contain("no package `~/campertron-v050-candidate-221` exists")
                .And.Contain("- The process: not known [I].").And.Contain("is neither proven nor claimed").And.Contain("No product defect is proven"));
            Assert.That(Regex.IsMatch(Stated, @"\bthe process (was|is) (a |the )?(console host|conhost|helper)", Loose), Is.False, "no cause is claimed");
            Assert.That(Regex.IsMatch(Stated, @"PR #223\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FW cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FX")
                .And.Contain("whose native win-x64 web smoke test must pass before TD-86 is resolved"));
        }

        // ---- v0.5.0's candidate #223 accepted without the personal tests, TD-86 resolved (D179, record §FX) ----

        // the maintainer accepted candidate #223 for release preparation without running the personal tests, a one-time waiver:
        // the records say so and claim no item of the plan; the rule stays for later candidates; TD-86 is resolved by #223's
        // native win-x64 web smoke test; §FX has PR #223's completion and claims nothing of PR #224's own checks or merge;
        // nothing of v0.5.0 is tagged or published
        [Test]
        public void V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved()
        {
            string Decisions = Read("docs", "ai-context", "decisions.md");
            string Row = Decisions.Split('\n').Single(L => L.StartsWith("| D179 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("Candidate #223 accepted for `v0.5.0`'s release preparation without the personal tests, a one-time maintainer waiver")
                .And.Contain("its personal checklist not run, no item passed or claimed").And.Contain("for #223 only, later candidates still need the personal tests")
                .And.Contain("nothing tagged or published").And.Contain("[D179](history/decision-log-d132.md#d179)"));
            Assert.That(Cells(Decisions, "D178")[4], Is.EqualTo("D179"));
            Assert.That(Cells(Decisions, "D176")[4], Is.EqualTo("D177, D179"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d132.md");
            Assert.That(Log, Does.Contain("\n### D179\n").And.Contain("a one-time explicit maintainer waiver for candidate #223 only, not a path the repository already permitted")
                .And.Contain("no item of it is passed, failed or run, and none is claimed, implied or marked"));

            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Cells(Debt, "TD-86")[3], Is.EqualTo("resolved"));
            Assert.That(Cells(Debt, "TD-86")[5], Is.EqualTo("no"));
            Assert.That(Cells(Debt, "TD-86")[2], Does.StartWith("resolved (§FX, 2026-12-06; PR #223").And.Contain("the process #221 found stays unknown"));
            Assert.That(Debt, Does.Contain("Resolved or closed items of this section: TD-86 (`history/technical-debt.md`).").And.Not.Contain("\n### TD-86\n"));
            string History = Read("docs", "ai-context", "history", "technical-debt.md");
            Assert.That(History, Does.Contain("\n### TD-86\n").And.Contain("resolved by §FX (2026-12-06 UTC; PR #223)"));
            Assert.That(Regex.Matches(History, @"Added by §FX \(2026-12-06 UTC\)").Count, Is.EqualTo(2), "TD-84's and TD-85's records get a dated note each");

            string Current_ = Current();
            Assert.That(ChangesSince040(), Does.Contain("**Candidate #223 accepted without the personal tests, TD-86 resolved and `v0.5.0`'s curated notes** (D179, a one-time waiver:")
                .And.Contain("no item of the personal checklist was run or is claimed").And.Contain("nothing tagged or published): PR #224; §FX.")
                .And.Contain("PR #223's in §FX; PR #224's is owed to the next record."));
            // (the blockers as they stood until v0.6.0's publication, moved to §GG; since then the current state keeps the waiver's limit)
            Assert.That(Moved("Release blockers"), Does.Contain("Candidate #223 is accepted for release preparation without the personal tests, by the maintainer's one-time waiver (D179, §FX); no candidate blocker is open.")
                .And.Contain("The waiver was for #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it."));
            Assert.That(Section(Current_, "Release blockers"), Does.Contain("D179's waiver was for candidate #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it."));
            //(until the publication the blockers said it waited for the pre-tag dry run, the tag and the publication; moved to §FY)
            Assert.That(Moved050("§Release blockers"), Does.Contain("The publication waits for the separately approved pre-tag dry run, the tag and the publication"));
            Assert.That(Moved("Open risks: `v0.5.0`'s seven lines"), Does.Contain("**Candidate #223 without the personal tests (D179, §FX):** no person ran its checklist (CV01 to CV24)")
                .And.Contain("The notes claim no person's test."));
            Assert.That(V050RiskLine(), Does.Contain("no person ran candidate #223's checklist (CV01 to CV24, D179)"));
            Assert.That(Regex.Matches(Current_, @"personal tests? (of (candidate )?#2\d\d )?(were |was |are |is )?(passed|accepted)|#223[^.\n]*\bpassed (its|the) (maintainer's )?personal", Loose).Select(M => M.Value), Is.Empty,
                "no personal test is claimed passed");

            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FX\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FX exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr223 = Lines.Single(L => L.StartsWith("**PR #223's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr223, Does.Contain("adcd62ce83b4e307524dae3d9b1948b4b09fd60c").And.Contain("bc64bde803dc991dea63b4c23f233d1ae2ac1539")
                .And.Contain("722d566ea7645d940d36a74271ceb868ca13b8e3").And.Contain("818b4d482b2caddb2d0de5e6ad8b30b02aa0f6b6").And.Contain("70d9c29def422586a5172155b6ef153b22d6213a")
                .And.Contain("CI #519 (47681768796").And.Contain("Release dry run #222 (47681768701").And.Contain("CI #520 (47683544957")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string Candidate = Lines.Single(L => L.StartsWith("**Candidate #223** [V]", StringComparison.Ordinal));
            Assert.That(Candidate, Does.Contain("47684581687").And.Contain("`workflow_dispatch` without inputs").And.Contain("`0.0.0-dryrun.223`")
                .And.Contain("28 succeeded and the two publication jobs were skipped"));
            Assert.That(Lines.Single(L => L.StartsWith("The native win-x64 smoke test (146197579635", StringComparison.Ordinal)), Does.Contain("\"job object after the web UI ended: empty (1 process in all)\""));
            string Personal = Lines.Single(L => L.StartsWith("**Candidate #223's personal tests** [V]", StringComparison.Ordinal));
            Assert.That(Personal, Does.Contain("not run").And.Contain("no item of it is passed, failed or run, and none is claimed, implied or marked"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("**a one-time explicit maintainer waiver for candidate #223 only**").And.Contain("Kept as a limitation: which process Release dry run #221 found is still not known")
                .And.Contain("No final tag, release or publication of `v0.5.0` exists"));
            Assert.That(Regex.IsMatch(Stated, @"PR #224\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FX cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FY"));
        }

        // ---- v0.5.0's publication (record §FY) ----

        // a paragraph of a record: from the line that starts with Start to the next blank line
        private static string Paragraph(string[] Lines, string Start)
        {
            int First = Array.FindIndex(Lines, L => L.StartsWith(Start, StringComparison.Ordinal));
            Assert.That(First, Is.GreaterThanOrEqualTo(0), "the paragraph " + Start + " exists");
            return string.Join("\n", Lines.Skip(First).TakeWhile(L => L.Length > 0));
        }

        // §FY records PR #224's completion, the pre-tag dry run #224, the tag and its one push, Release run #225, the release with
        // its 17 assets and their digests, GHCR's index with its platform and attestation manifests, the verification and what
        // was not done; it is indexed and claims nothing of its own pull request's checks or merge; the candidates keep their
        // dispositions, D179's waiver stays #223's only, TD-79 stays open; each block it moved has the bytes and hash it gives
        [Test]
        public void V050sPublication_IsRecordedInFy_WithItsIdentities_AndTheCandidatesKeepTheirDispositions()
        {
            string Record_ = Record050();
            string[] Lines = Record_.Split('\n');
            Assert.That(Paragraph(Lines, "**PR #224's completion** [V]"), Does.Contain("f2f7f4ae6afc0912eb528ebb87903686526414e7").And.Contain("818b4d482b2caddb2d0de5e6ad8b30b02aa0f6b6")
                .And.Contain("353890ff0742d3be7545cebde0caeddf4b0ecaca").And.Contain(Commit050).And.Contain(Tree050).And.Contain("CI #521 (47694555246").And.Contain("CI #522 (47695611743")
                .And.Contain("attempt 1").And.Contain("No automatic Release dry run (its path filter) and no Pages run").And.Contain("deleted locally and remotely"));
            Assert.That(Paragraph(Lines, "**The pre-tag Release dry run #224** [V]"), Does.Contain("47700404208").And.Contain("`0.0.0-dryrun.224`").And.Contain(Commit050)
                .And.Contain("28 jobs succeeded, the two publication jobs").And.Contain(Body050).And.Contain("attempt 1, never rerun"));
            Assert.That(Paragraph(Lines, "**The tag** [V]"), Does.Contain(TagObject050).And.Contain("message \"Campertron 0.5.0\"").And.Contain("unsigned").And.Contain(Commit050).And.Contain(Tree050));
            Assert.That(Paragraph(Lines, "**The push** [V]"), Does.Contain("`git push origin v0.5.0`, that ref only, no force").And.Contain("the remote references gained only those two lines"));
            Assert.That(Paragraph(Lines, "**Release run #225** [V]"), Does.Contain(RunId050).And.Contain("attempt 1, never rerun").And.Contain("30 of 30 jobs succeeded, none skipped")
                .And.Contain("**TD-79 did not occur**").And.Contain("linux-arm (146263421899) emulated"));
            string Release = Paragraph(Lines, "**The GitHub release** [V]");
            Assert.That(Release, Does.Contain("ID " + ReleaseId050).And.Contain("not a draft, not a prerelease, immutable, Latest").And.Contain("12,878 bytes, SHA-256 `" + Body050 + "`")
                .And.Contain("17 assets, none duplicate, missing or unexpected"));
            // the 17 assets: the 16 archives of the two programs for the eight targets and the checksums, each with its ID, size,
            // type and full digest, each once
            string[] Targets = { "linux-arm64", "linux-arm", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" };
            var Expected = new List<string>();
            foreach (string App in new[] { "console", "gui" })
            {
                Expected.AddRange(Targets.Select(Rid => "campertron-" + App + "-0.5.0-" + Rid + (Rid.StartsWith("win", StringComparison.Ordinal) ? ".zip" : ".tar.gz")));
            }
            Expected.Add("SHA256SUMS.txt");
            List<string[]> Assets = Lines.Where(L => Regex.IsMatch(L, @"^\| (campertron-|SHA256SUMS)")).Select(L => L.Split('|').Skip(1).SkipLast(1).Select(C => C.Trim()).ToArray()).ToList();
            Assert.That(Assets.Select(A => A[0]), Is.EqualTo(Expected), "the 17 assets, each once, in the release's order");
            foreach (string[] Asset in Assets)
            {
                Assert.That(Asset[1], Does.Match(@"^8427\d{5}$"), Asset[0] + ": its asset ID");
                Assert.That(Asset[2], Does.Match(@"^\d{4,8}$"), Asset[0] + ": its size");
                Assert.That(Asset[3], Does.Match(@"^(application/(x-gtar|zip)|text/plain; charset=utf-8)$"), Asset[0] + ": its type");
                Assert.That(Asset[4], Does.Match(@"^`[0-9a-f]{64}`$"), Asset[0] + ": its full digest");
            }
            Assert.That(Assets.Select(A => A[1]).Distinct().Count(), Is.EqualTo(17));
            Assert.That(Assets.Select(A => A[4]).Distinct().Count(), Is.EqualTo(17));
            Assert.That(Paragraph(Lines, "**The attestations** [V]"), Does.Contain("17 subjects").And.Contain("ref `refs/tags/v0.5.0`").And.Contain("run 47705752767 attempt 1"));
            string Ghcr = Paragraph(Lines, "**GHCR** [V]");
            Assert.That(Ghcr, Does.Contain("`0.5.0`, `0.5` and `latest` each serve the run's validated index `" + Image050 + "`").And.Contain("33 tags became 36")
                .And.Contain("`0.4.0` and `0.4` stay at `265561475f…`"));
            foreach (string Manifest in Manifests050)
            {
                Assert.That(Ghcr, Does.Contain("`" + Manifest + "`"), "§FY gives the manifest " + Manifest + " in full");
            }
            Assert.That(Paragraph(Lines, "**The independent re-verification** [V]"), Does.Contain("17 of 17 equal to GitHub's size and digest, 0 mismatches").And.Contain("`gh attestation verify` 17 of 17"));
            Assert.That(Paragraph(Lines, "**The verification after the publication** [V]"), Does.Contain("5 of 5").And.Contain("`searchValue: 1`, `totalHumans: 1`, `consecutiveDays: 1`")
                .And.Contain("no request reached recreation.gov, and no email or ntfy notification was sent"));
            Assert.That(Paragraph(Lines, "**Unchanged and not done** [V]"), Does.Contain("Pages had no run since #3").And.Contain("nothing was announced, and `v0.6.0` was not begun"));
            Assert.That(Paragraph(Lines, "**The evidence**"), Does.Contain("a person's test of `v0.5.0` (D179)").And.Contain("no new native platform test by this pull request")
                .And.Contain("`~/campertron-v050-candidate-217/`, `-219/`, `-223/`").And.Contain("`~/campertron-v050-release-221-evidence/`"));
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FZ")
                .And.Contain("the site's update for the published `v0.5.0`").And.Contain("its own approval"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  >", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #225\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FY cannot know its own pull request's checks or merge");
            Assert.That(Regex.Matches(Stated, @"personal tests? (of (candidate )?#2\d\d )?(were |was |are |is )?(passed|accepted)", Loose).Select(M => M.Value), Is.Empty, "no personal test is claimed passed");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §FY, with the text moved from `../current-state.md` on 2026-12-06 UTC at its end (each block with its bytes and SHA-256) | `v0.5.0`'s publication"));

            // the candidates: #223 the release's, accepted once without the personal tests; #217 and #219 rejected; #221 none
            Assert.That(Paragraph(Lines, "**Candidate #223, finally** [V]"), Does.Contain("accepted for release preparation without the personal tests by the maintainer's one-time waiver for it only (D179, §FX)")
                .And.Contain("No item of the candidate's checklist").And.Contain("Candidates #217 and #219 stay rejected (D177, D178) and Release dry run #221 failed and was no candidate (§FW)"));
            string Current_ = Current();
            // (since §GD the roadmap position pointed to the blockers' account, its former sentence in that record; since §GH that
            // bullet is in §GH, and the published versions' bullet points to it)
            Assert.That(MovedGH("Roadmap position: `v0.5.0`'s bullet"), Does.Contain("Release run #225 published release 471572897; its candidates and their acceptance: §Release blockers."));
            Assert.That(Section(Current_, "Roadmap position"), Does.Contain("§GH, §HB, §HQ, then §IJ (with `v0.4.0`'s and `v0.5.0`'s own bullets)").And.Contain("`v0.5.0` (2026-12-06, §FY)"));
            Assert.That(MovedIJ("Roadmap position: the published versions"), Does.Contain("§GH, §HB, then §HQ (with `v0.4.0`'s and `v0.5.0`'s own bullets)"), "from §HQ until §IJ");
            Assert.That(MovedHQ("Roadmap position: the published versions"), Does.Contain("§GH, then §HB (with `v0.4.0`'s and `v0.5.0`'s own bullets)"), "from §HB until §HQ");
            Assert.That(MovedHB("Roadmap position: the published versions"), Does.Contain("then §GH (with `v0.4.0`'s and `v0.5.0`'s own bullets)"), "until §HB");
            Assert.That(Moved("Release blockers"), Does.Contain("Candidates #217 and #219 each failed the maintainer's personal test and are rejected (D177, D178), and Release dry run #221 failed and is no candidate (§FW)")
                .And.Contain("Candidate #223 is accepted for release preparation without the personal tests, by the maintainer's one-time waiver (D179, §FX)"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md"),
                Does.Contain("Candidates #217 and #219 are rejected (D177, D178), Release dry run #221 is no candidate (§FW), and candidate #223 was accepted without the personal tests, by the maintainer's one-time waiver for it only (D179, §FX)."));
            Assert.That(Moved("Release blockers"), Does.Contain("No release blocker is open: `v0.5.0` is published (§FY).").And.Contain("The waiver was for #223 only"));
            Assert.That(Section(Current_, "Release blockers"), Does.Contain("TD-79 stays open with its stop rule (§Open risks)."));
            Assert.That(Cells(Read("docs", "ai-context", "technical-debt.md"), "TD-79")[3], Does.StartWith("open"), "TD-79 stays open");
            Assert.That(Section(Current_, "Open risks"), Does.Contain("**TD-79 (D165, §FI):**"));

            // every block §FY moved is the text it says, with the bytes and the hash it gives
            int Blocks = 0;
            foreach (Match Block in Regex.Matches(Record_, @"(?<=\n)- \*\*[^\n]*\*\* \(lines (\d+) to (\d+); ([\d,]+) bytes, SHA-256 `([0-9a-f]{64})`\):\n((?:  >[^\n]*(?:\n|$))+)"))
            {
                string Text = string.Join("\n", Block.Groups[5].Value.TrimEnd('\n').Split('\n').Select(L => L == "  >" ? string.Empty : L.Substring(4)));
                byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Text);
                Assert.That(Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(Block.Groups[3].Value), "lines " + Block.Groups[1].Value + ": its bytes");
                Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes)), Is.EqualTo(Block.Groups[4].Value), "lines " + Block.Groups[1].Value + ": its hash");
                Assert.That(Text.Split('\n').Length, Is.EqualTo(int.Parse(Block.Groups[2].Value) - int.Parse(Block.Groups[1].Value) + 1), "lines " + Block.Groups[1].Value + ": its lines");
                Blocks++;
            }
            Assert.That(Blocks, Is.EqualTo(9), "§FY moved nine blocks");
            Assert.That(ChangesSince040(), Does.StartWith("The changes between `v0.3.0` and `v0.4.0`: `history/validation/fk_v0.4.0.md` §FM").And.Contain("PR #223's in §FX; PR #224's is owed to the next record."));
        }

        // §GG records PR #232's completion, the pre-tag dry run #235 with its three attempts, the tag and its one push, Release
        // run #236's attempt 1 (no macOS arm64 runner, nothing published) and attempt 2 (the maintainer's approved publication
        // recovery, one rerun of the failed job only), the release with its 17 assets and their digests, GHCR's index with its
        // platform and attestation manifests, the toolchain, the verification and what was not done; it is indexed, claims
        // nothing of its own pull request's checks or merge and no person's test of the published release; each block it moved
        // has the bytes (with its last line break, as §GF counts them) and the hash it gives
        [Test]
        public void V060sPublication_IsRecordedInGg_WithItsIdentities_AndOneApprovedRecoveryRerun()
        {
            string Record_ = Record();
            string[] Lines = Record_.Split('\n');
            Assert.That(Paragraph(Lines, "**PR #232's completion** [V]"), Does.Contain("cbb6601730677f0c5eaa2b4d5e642bcb9a4fea28").And.Contain("57dd89944b475b4499c54c66e285fe1556a0d0cb")
                .And.Contain("f0e0cdbb1d365b6d2cecc149660a59b181eab8fe").And.Contain("6c74977279a9bdfcbd8e4f594613004cc181e05e").And.Contain(Commit).And.Contain(Tree)
                .And.Contain("CI #541 (48143819708").And.Contain("CI #542 (48146360472").And.Contain("2026-12-08T19:48:14Z").And.Contain("7,087 tests"));
            string PreTag = Paragraph(Lines, "**The pre-tag Release dry run #235** [V]");
            Assert.That(PreTag, Does.Contain("48151191452").And.Contain("`0.0.0-dryrun.235`").And.Contain(Commit[..7]).And.Contain("**Attempt 2**").And.Contain("**Attempt 3**")
                .And.Contain("147786215261").And.Contain("147818203431").And.Contain("147858728682").And.Contain("runner 1000006686").And.Contain(Body[..8])
                .And.Contain("The toolchain moved between candidate #234 and #235"));
            Assert.That(Paragraph(Lines, "**The tag** [V]"), Does.Contain(TagObject).And.Contain("\"Campertron 0.6.0\"").And.Contain("Unsigned").And.Contain(Commit).And.Contain(Tree));
            Assert.That(Paragraph(Lines, "**The push** [V]"), Does.Contain("`git push origin v0.6.0`, that ref only, no force").And.Contain("The tag was never moved, deleted or pushed again."));
            Assert.That(Paragraph(Lines, "**Release run #236, attempt 1** [V]"), Does.Contain(RunId).And.Contain("**failure, nothing published.**").And.Contain("147880361372")
                .And.Contain("runner ID 0, no runner name, label `macos-26`, 0 steps").And.Contain("skipped with 0 steps"));
            string Recovery = Paragraph(Lines, "**The recovery: attempt 2** [V]");
            Assert.That(Recovery, Does.Contain("`gh run rerun 48177454681 --failed` at 23:14:54 UTC, once, exit 0").And.Contain("The loop stopped at it; no other rerun was requested.")
                .And.Contain("job 147896866713").And.Contain("runner 1000006717").And.Contain("`macos-26-arm64` 20261130.0538.1").And.Contain("`SMOKE result=pass`")
                .And.Contain("job 147897363718").And.Contain("job 147898183658").And.Contain("carried forward unchanged"));
            string Release = Paragraph(Lines, "**The GitHub release** [V]");
            Assert.That(Release, Does.Contain("ID " + ReleaseId).And.Contain("not a draft, `prerelease: false`, **immutable**, **Latest**").And.Contain("13,490 bytes, SHA-256 `" + Body + "`")
                .And.Contain("never edited by hand"));
            // the 17 assets: the 16 archives of the two programs for the eight targets and the checksums, each with its ID, size
            // and full digest, each once; the osx-arm64 archives are the ones the recovery's smoke test downloaded
            string[] Targets = { "linux-arm64", "linux-arm", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" };
            var Expected = new List<string>();
            foreach (string App in new[] { "console", "gui" })
            {
                Expected.AddRange(Targets.Select(Rid => "campertron-" + App + "-0.6.0-" + Rid + (Rid.StartsWith("win", StringComparison.Ordinal) ? ".zip" : ".tar.gz")));
            }
            Expected.Add("SHA256SUMS.txt");
            List<string[]> Assets = Lines.Where(L => Regex.IsMatch(L, @"^\| \d+ \| `(campertron-|SHA256SUMS)")).Select(L => L.Split('|').Skip(1).SkipLast(1).Select(C => C.Trim().Trim('`')).ToArray()).ToList();
            Assert.That(Assets.Select(A => A[1]), Is.EquivalentTo(Expected), "the 17 assets, each once");
            foreach (string[] Asset in Assets)
            {
                Assert.That(Asset[0], Does.Match(@"^8527\d{5}$"), Asset[1] + ": its asset ID");
                Assert.That(Asset[2], Does.Match(@"^\d{4,8}$"), Asset[1] + ": its size");
                Assert.That(Asset[3], Does.Match(@"^[0-9a-f]{64}$"), Asset[1] + ": its full digest");
            }
            Assert.That(Assets.Select(A => A[0]).Distinct().Count(), Is.EqualTo(17));
            Assert.That(Assets.Select(A => A[3]).Distinct().Count(), Is.EqualTo(17));
            foreach (string Program in new[] { "console", "gui" })
            {
                string Digest = Assets.Single(A => A[1] == "campertron-" + Program + "-0.6.0-osx-arm64.tar.gz")[3];
                Assert.That(Recovery, Does.Contain("`" + Digest + "`"), Program + ": the published osx-arm64 archive is the one the recovery's smoke test ran");
            }
            Assert.That(Paragraph(Lines, "**The attestations** [V]"), Does.Contain("17 subjects").And.Contain("`refs/tags/v0.6.0`").And.Contain("run 48177454681 attempt 2"));
            string Ghcr = Paragraph(Lines, "**GHCR** [V]");
            Assert.That(Ghcr, Does.Contain("`0.6.0`, `0.6` and `latest` each serve the same index bytes, `" + Image + "`").And.Contain("The tags went from 36 to 39")
                .And.Contain("`latest` moved forward from `0.5.0`'s `bd97611a…` (D59)").And.Contain("`0.5.0` and `0.5` stay at `" + Image050 + "`"));
            foreach (string Manifest in Manifests)
            {
                Assert.That(Ghcr, Does.Contain("`" + Manifest + "`"), "§GG gives the manifest " + Manifest + " in full");
            }
            Assert.That(Paragraph(Lines, "**The toolchain** [V]"), Does.Contain("the SDK `11.0.101`").And.Contain("the runtime 11.0.1 in every archive").And.Contain("candidate #234 had the SDK `11.0.100` and the runtime 11.0.0"));
            Assert.That(Paragraph(Lines, "**The evidence by kind** [V]"), Does.Contain("**Emulated:** linux-arm (QEMU user mode)").And.Contain("No person ran a published program on macOS"));
            Assert.That(Paragraph(Lines, "**The verification after the publication** [V]"), Does.Contain("16 of 16").And.Contain("6 of 6").And.Contain("`SMOKE result=pass`").And.Contain("4 of 4")
                .And.Contain("14 of 14 container checks with `--network none`").And.Contain("**TD-79 did not occur.**"));
            Assert.That(Paragraph(Lines, "**The independent re-verification** [V]"), Does.Contain("17 of 17 equal to GitHub's size and digest, 0 mismatches").And.Contain("`gh attestation verify` 17 of 17"));
            Assert.That(Paragraph(Lines, "**Unchanged and not done** [V]"), Does.Contain("Pages had no run since #4").And.Contain("nothing was announced, and the Unraid milestone was not begun"));
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§GH")
                .And.Contain("the README's publication-time edits").And.Contain("the site's update for the published `v0.6.0`").And.Contain("its own approval"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  >", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #233\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§GG cannot know its own pull request's checks or merge");
            Assert.That(Regex.Matches(Stated, @"\b(the )?(published release|`v0\.6\.0`|0\.6\.0) (was |is )?(tested|tried|checked) by (a person|the maintainer|hand)\b|\bpersonal tests? of (the published|`v0\.6\.0`|#235|#236)", Loose).Select(M => M.Value),
                Is.Empty, "no person's test of the published release or its runs is claimed");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §GG, with the text moved from `../current-state.md` on 2026-12-08 UTC at its end (each block with its bytes and SHA-256) | `v0.6.0`'s publication"));

            // every block §GG moved is the text it says, with the bytes (its last line break counted) and the hash it gives
            int Blocks = 0;
            foreach (Match Block in Regex.Matches(Record_, @"(?<=\n)- \*\*[^\n]*\*\* \(lines? (\d+)(?: to (\d+))?; ([\d,]+) bytes, SHA-256 `([0-9a-f]{64})`\):\n((?:  >[^\n]*(?:\n|$))+)"))
            {
                string Text = string.Join("\n", Block.Groups[5].Value.TrimEnd('\n').Split('\n').Select(L => L == "  >" ? string.Empty : L.Substring(4))) + "\n";
                byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Text);
                string First = Block.Groups[1].Value, Last = Block.Groups[2].Success ? Block.Groups[2].Value : First;
                Assert.That(Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(Block.Groups[3].Value), "line " + First + ": its bytes");
                Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes)), Is.EqualTo(Block.Groups[4].Value), "line " + First + ": its hash");
                Assert.That(Text.TrimEnd('\n').Split('\n').Length, Is.EqualTo(int.Parse(Last) - int.Parse(First) + 1), "line " + First + ": its lines");
                Blocks++;
            }
            Assert.That(Blocks, Is.EqualTo(11), "§GG moved eleven blocks");
            Assert.That(ChangesSince050(), Does.StartWith("The changes between `v0.4.0` and `v0.5.0`").And.Contain("PR #232's is owed to the next record."));
        }

        // ---- the README's publication-time edits for v0.6.0 (record §GH) ----

        // ss18 recaptured from the release commit with v0.6.0's words, and phase 25's file, which the site keeps until its update
        private const string Ss18 = "c376bcfcffa2bcda97e73ff0f38b227a0605e548ac1c0094331b0572de25ffc0";
        private const string Ss18Former = "6234c3454883734bf176df5b641ec5cb7374262d1a7459578be6c7babf31aa3b";
        // since §HC the README's ss18 is the recapture for the published 0.6.1 (V061ReadmeTests)
        private const string Ss18HC = "bf667aa16f7dfe7ab64a6bd328028582cfcfdee0262d3f15cfed9e23cd4b1317";

        // what a user reads names no internal identifier, run, candidate, runner or recovery of the publication
        internal const string InternalWords = @"\b(PS|TD|RL|RV|RP|RF|SA|PA|PX|DC|SF|CV|ER|WS|MX|PT)-\d{2}\b|\bD\d{2,3}\b|§[A-Z]{1,2}\b|\bcandidates? #?\d+|\b(dry run|Release run|CI|Pages run) #\d+"
            + @"|\bosx-arm64 smoke|\bhosted runners?\b|\b(failed-job )?reruns?\b|\b(publication )?recovery\b|\bruntime 11\.0\.\d\b|\battempt [12]\b|\bParity Sync\b";

        private static (int Width, int Height) PngSize(byte[] Png) =>
            ((Png[16] << 24) | (Png[17] << 16) | (Png[18] << 8) | Png[19], (Png[20] << 24) | (Png[21] << 16) | (Png[22] << 8) | Png[23]);

        [Test]
        public void TheReadmesEditsForV060_AreRecordedInGh_WithSs18Recaptured_AndTheSiteUnraidAndAnnouncementGated()
        {
            // the screenshot: the recapture, not the former image; its size; shown with its path, width and description by
            // the README and the desktop guide; the site's copy the former image until the site's update (D87, D170)
            // (since §HC the README's file is the recapture for the published 0.6.1, and §GH's recapture is the site's copy until
            // the site's update for it: V061ReadmeTests and WebsiteTests read both)
            byte[] Shot = File.ReadAllBytes(DocumentationTests.Repo("docs", "ss18.png"));
            Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Shot)), Is.EqualTo(Ss18HC).And.Not.EqualTo(Ss18).And.Not.EqualTo(Ss18Former), "docs/ss18.png is §HC's recapture");
            Assert.That(PngSize(Shot), Is.EqualTo((1574, 1424)), "phase 25's size and cut");
            // (the site's copy stayed the former image until the site's update; from it, §GJ, to the site's update for 0.6.1, §HD, it
            // was §GH's recapture, and since §HD it is §HC's, the README's again: WebsiteTests)
            Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(DocumentationTests.Repo("site", "img", "ss18.png")))), Is.EqualTo(Ss18HC),
                "since the site's update for 0.6.1 (§HD) the site's copy is §HC's recapture");
            foreach ((string Name, string Text, string Src) in new[] { ("README.md", Read("README.md"), "docs/ss18.png"), ("docs/desktop.md", Read("docs", "desktop.md"), "ss18.png") })
            {
                Match Img = Regex.Match(Text, @"<img src=""" + Regex.Escape(Src) + @""" width=""787"" alt=""([^""]+)"">");
                Assert.That(Img.Success, Is.True, Name + " shows ss18 by its path, with its width and description");
                Assert.That(Img.Groups[1].Value, Does.StartWith("The desktop app in the dark theme with its five tabs").And.Contain("a new search starts blank and is not enabled"), Name + ": the description says what it shows");
            }
            // (§GH's record of the file until §HC, which replaced the row: the row is now §HC's file's, and §GH's hash its own)
            Assert.That(Read("docs", "ai-context", "v0.4.0-documentation.md"), Does.Contain("| `docs/ss18.png` | 1574×1424 | 205,202 | `" + Ss18HC + "` |").And.Contain("`ss18` §GH's, SHA-256 `c376bcfc…`"), "the screenshot's record");
            // the README: no internal identifier, run, candidate or recovery; its features name no version; no claim that the
            // site shows the new release, that a Community Applications template exists, or an announcement
            string Readme = Read("README.md");
            Assert.That(Regex.Matches(Readme, InternalWords, Loose).Select(M => M.Value), Is.Empty, "no internal identifier or publication history");
            Assert.That(Regex.IsMatch("Release run #236 needed a rerun after the osx-arm64 smoke test (PS-16, §GG).", InternalWords, Loose), Is.True);
            Assert.That(Regex.Matches(string.Join("\n", Readme.Split('\n').Where(L => L.StartsWith("- **", StringComparison.Ordinal))), @"\bv?\d+\.\d+(\.\d+)?\b").Select(M => M.Value), Is.Empty, "the features name no version");
            string SiteClaim = @"(campertron\.com|\bwebsite\b|\bsite\b)[^.\n]*\bv?0\.6(\.0)?\b|\bv?0\.6(\.0)?\b[^.\n]*(campertron\.com|\bwebsite\b|\bsite\b)";
            Assert.That(Regex.Matches(Readme, SiteClaim, Loose).Select(M => M.Value), Is.Empty, "the README does not claim the site shows 0.6.0");
            Assert.That(Regex.IsMatch("The website now describes 0.6.0.", SiteClaim, Loose), Is.True);
            List<string> Templates = UserTexts().SelectMany(T => DocumentationTests.Sentences(T.Text).Where(S => S.Contains("Community Applications", StringComparison.OrdinalIgnoreCase)).Select(S => T.Name + ": " + S)).ToList();
            // (until §GV the guides said there was no Community Applications template; since D192, by the maintainer's instruction,
            // that Campertron is not yet listed there; since §HF, when Campertron is listed (submission 1133), the Docker guide and the
            // troubleshooting guide say so, and only they: UnraidMilestoneCloseoutTests reads their words)
            Assert.That(RecordHF(), Does.Contain("submission 1133"));
            Assert.That(Templates.Where(S => !Regex.IsMatch(S, @"\b(There is )?no (Unraid )?Community Applications template\b|\bCampertron is not yet listed in (Unraid )?Community Applications\b", Loose)
                && !S.StartsWith("docs/docker.md: ", StringComparison.Ordinal) && !S.StartsWith("docs/troubleshooting.md: ", StringComparison.Ordinal)), Is.Empty, "no Community Applications availability is claimed elsewhere:\n" + string.Join("\n", Templates));
            Assert.That(Readme, Does.Not.Contain("Community Applications"));
            // the record: what began and ended, PR #233's completion, the edits, the recapture, the cleanup, the gates
            string Record_ = RecordGH();
            Assert.That(Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md"), Does.Contain("\n### GH. PR #233's completion, and `v0.6.0`'s README publication-time edits with `ss18`'s recapture\n"));
            Assert.That(Record_, Does.Contain("no release, asset, body, tag or GHCR change; no `site/`, Pages, Cloudflare, DNS, ruleset or hosted-setting change; no announcement. Nothing of the Unraid Community Applications milestone was begun.")
                .And.Contain("no product code, project file, workflow, Dockerfile, dependency, release note or package"));
            Assert.That(Record_, Does.Contain("`c77db443546540de599b976a1ffba6300f41e678`").And.Contain("CI #543 (run 48193888621").And.Contain("`814b5f6611fbfa2074d330130ffb99fce5d2a18e`")
                .And.Contain("`9e8483a5a5002f6e9f74a69901a8de119c03e2a9`").And.Contain("Post-merge CI #544 (run 48195456768").And.Contain("unit 5,319 passed and 32 skipped of 5,351"));
            Assert.That(Record_, Does.Contain("`" + Ss18 + "`").And.Contain("`" + Ss18Former + "`").And.Contain("borders 31, 0, 32 and 9").And.Contain("`site/img/ss18.png` stays the former image"));
            Assert.That(Record_, Does.Contain("`" + TagObject + "`").And.Contain("`" + Commit + "`").And.Contain("`" + Tree + "`").And.Contain("Release 474459389").And.Contain("`" + Body + "`"));
            Assert.That(Record_, Does.Contain("`campertron-candidate:0.0.0-dryrun.235`").And.Contain("`f308eec2d459`").And.Contain("The package and the four evidence folders were not changed."));
            string Owed = Record_.Split('\n').Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal));
            Assert.That(Owed, Does.Contain("§GI").And.Contain("the site's update for the published `v0.6.0` (D87, D170").And.Contain("the Unraid Community Applications milestone (D184), which starts only once")
                .And.Contain("Nothing is announced (D169)."));
            string Stated = string.Join("\n", Record_.Split('\n').Where(L => !L.StartsWith("  >", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #234\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§GH cannot know its own pull request's checks or merge");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §GH, with the text moved from `../current-state.md` on 2026-12-09 UTC at its end (each block with its bytes and SHA-256) | PR #233's completion"));
            // the current state: the README's edits done, the site's update owed with its own approval, the Unraid milestone
            // not begun and after it, no announcement; v0.6.0's identity and TD-79 kept
            string Current_ = Current();
            // (until §HB, which moved the section when `v0.6.1` was published; since §HB `v0.6.0` keeps its identity in one line)
            Assert.That(MovedHB("Latest release"), Does.Contain("`v0.6.0`, Latest and immutable").And.Contain(TagObject).And.Contain(Body));
            // (from §HB until §HQ, which moved the section when `v0.7.0` was published)
            Assert.That(MovedHQ("Latest release: `v0.6.1`"), Does.Contain("`v0.6.0` is release 474459389 (tag object `977474d1…` on `6384b21`, body `ae86ecf4…`, §GG)"));
            Assert.That(Section(Current_, "Open risks"), Does.Contain("- **TD-79 (D165, §FI):**").And.Not.Contain("Until the site's update its copy of `ss18`"));
            // (until the site's update the risk said the site's copy of ss18 showed the former words; that line moved to §GJ)
            Assert.That(MovedGJ("Open risks: `v0.6.0`"), Does.Contain("Until the site's update its copy of `ss18` shows two sentences PR 3 changed. Former text: §GG, then §GH."));
            // (since §GO the completed items are one short line; the line as it was is in §GO)
            string Boundaries = BoundariesInFull();
            Assert.That(Boundaries, Does.StartWith("\n- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0` and D184 (2026-12-08) places the Unraid milestone;")
                .And.Contain("\n  Done: a campertron.com landing page after `v0.2.0`").And.Contain("These four lines' former text: §GH.\n  The Unraid Community Applications milestone (D184")
                .And.Contain("D187 locks its scope, decisions and gates (`unraid-ca-plan.md`); it is paused since its Phases D and E proved a container Beam defect (§GM).")
                .And.Contain("\n  `v0.6.1` container-aware Beam (D188, 2026-12-09; `v0.6.1-plan.md`): the patch release D184's rule gives that defect, inside the Unraid milestone and before `v0.7.0`."));
            // (until D188 the line said the audit was done and the template work not begun; that line moved to §GM)
            Assert.That(MovedGM("Roadmap boundaries: the Unraid milestone"), Does.Contain("Its read-only audit is done (2026-12-09, §GL) and D187 locks its scope, decisions and gates (`unraid-ca-plan.md`)"));
            // (until D187 the line said the milestone was not begun and had no scope yet; that line moved to §GL)
            Assert.That(MovedGL("Roadmap boundaries: the Unraid milestone"), Does.Contain("It is not begun; its exact scope and prerequisites are defined after `v0.6.0` is complete"));
            Assert.That(Regex.Matches(Boundaries, @"`v0\.6\.0` Parity Sync").Count, Is.EqualTo(1), "v0.6.0's item once, in the completed items' line");
            Assert.That(MovedGH("Roadmap boundaries: the published versions and the landing page"), Does.StartWith("  a campertron.com landing page after `v0.2.0`")
                .And.EndWith("**PUBLISHED** on 2026-12-08, immutable and verified (§GG); its scope was locked by D180. Former text: §GG."));
            Assert.That(Regex.Matches(Current_, @"\bUnraid[^.\n]*\b(is begun|has begun|started|in work|submitted)\b|\bsite's update for `v0\.6\.0` (was merged|is deployed)\b|\b(was|is) announced\b", Loose).Select(M => M.Value), Is.Empty,
                "nothing says the Unraid milestone began, the site's update is merged or deployed, or the release was announced");
            Assert.That(Read("docs", "ai-context", "v0.6.0-readiness.md"), Does.Contain("\n## After the publication: the README's edits\n").And.Contain("- **RP19's README part is done** (§GH)")
                .And.Contain("- **Still owed, with its own approval:** the site's update for `v0.6.0` (D87, D170), which refreshes the site's copy of `ss18`; nothing is announced, the Unraid milestone is not begun, and TD-79 stays open with its stop rule."));
            Assert.That(Section(Current_, "The `v0.5.0` release"), Is.EqualTo("\nPublished on 2026-12-06 (§FY). This section's text moved unchanged to `history/validation/gc_v0.6.0.md` §GH on 2026-12-09.\n"));
            Assert.That(Section(Current_, "The `v0.4.0` release"), Is.EqualTo("\nPublished on 2026-12-05 (§FM). This section's text moved unchanged to `history/validation/gc_v0.6.0.md` §GH on 2026-12-09.\n"));

            // every block §GH moved is the text it says, with the bytes (its last line break counted) and the hash it gives
            Assert.That(VerifiedMovedBlocks(Record_), Is.EqualTo(11), "§GH moved eleven blocks");
            Assert.That(MovedGH("§The `v0.5.0` release: its text"), Does.StartWith("Published on 2026-12-06 22:00:04 UTC by Release run #225"));
            Assert.That(MovedGH("§The `v0.4.0` release: its text"), Does.StartWith("Published on 2026-12-05 13:48:58 UTC by Release run #210"));
        }

        // ---- PR #234's completion (record §GI) ----

        // §GI records what PR #234 could not know of itself, each identity in full: its checks, its merge, the check after it
        // and its cleanup; and what it did, as the merged tree has it: the README's current release, the Docker command, ss18
        // and the records, with the fold's defect it caught before its first commit; and that no site, Pages, Unraid or
        // announcement work happened with it
        [Test]
        public void PR234sCompletion_IsRecordedInGi_WithEveryIdentityInFull_ItsChecksMergeAndCleanup()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md");
            Assert.That(File_, Does.StartWith("# Validation records from §GI: after `v0.6.0`'s publication\n")
                .And.Contain("\n### GI. PR #234's completion: `v0.6.0`'s README publication-time edits, merged and checked\n"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §GI | PR #234's completion"), "§GI is indexed");
            string Stated = string.Join("\n", RecordGI().Split('\n').Where(L => !L.StartsWith("  >", StringComparison.Ordinal)));
            foreach (string Fact in new[]
            {
                // the pull request: its branch and base, each commit, the head; the tested merge and its tree
                "PR #234 (branch `v0.6.0/readme-publication-edits`, base `9e8483a5a5002f6e9f74a69901a8de119c03e2a9`",
                "`fd053d5b7c4a4fff39b51ca868a6ba0d2f510518`", "`a6f6830454642749238b2a397136e42264330290`", "`0234d7c5cb57e2ede8e813491800e9a07451b492`",
                "`0519e4f067ecd4ae9ca533b4b1ad13c5d3f9250d`", "`ad166cf757c3ae0bcc35eddb53edb76d18d02284`",
                // its checks, its merge and the check after it
                "CI #545 (48206505612, `pull_request`, attempt 1", "147971633532", "147971634182",
                "`88a5246f8e75a212118271d313c64a20bbeaee71`", "at 01:47:53 UTC", "CI #546 (48207834042, `push`, attempt 1", "147976136923", "147976136715",
                "`CampertronUnitTests` 5,320 passed and 32 skipped of 5,352", "`CampertronGUITests` 873 of 873", "`CampertronWebTests` 862 passed and 2 skipped of 864",
                "1,537 passed and 42 skipped of 1,579",
                // what it changed, as the merged tree has it
                "`https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.0`", "`ghcr.io/shaunanthonyhathaway/campertronconsole:0.6.0 --web`",
                "`" + Ss18 + "`", "1574×1424", "209,434 bytes", "borders 31, 0, 32 and 9", "`6384b21`",
                // the fold's defect caught before the first commit and its guard; the controls; the core; the cleanup
                "caught before the first commit", "NH01 to NH21", "121,268", "119,983", "`campertron-candidate:0.0.0-dryrun.235`", "`f308eec2d459`",
                "deleted locally and remotely",
                // the published identities, unchanged after the merge
                "`" + TagObject + "`", "`" + Body + "`", "release 474459389",
            })
            {
                Assert.That(Stated, Does.Contain(Fact), "§GI: " + Fact);
            }
            // nothing of the site, Pages, the Unraid milestone or an announcement happened with PR #234
            Assert.That(Stated, Does.Contain("No Release dry run (its path filter) and no Pages run").And.Contain("no `site/` change")
                .And.Contain("the Unraid Community Applications milestone was not begun").And.Contain("Nothing was announced"));
            Assert.That(Regex.IsMatch(Stated, @"\bPages (run )?#([5-9]|\d{2,})\b"), Is.False, "§GI names no Pages run after #4");
        }

        // ---- the records' links and what they name ----

        [Test]
        public void ThePublicationRecords_LinkOnlyToFilesThatExist_AndNameNoAddressSecretOrUserFolder()
        {
            string AiContext = DocumentationTests.Repo("docs", "ai-context");
            var Texts = new List<(string Name, string Folder, string Text)>
            {
                ("current-state.md", AiContext, Current()),
                ("roadmap-plans.md", AiContext, Read("docs", "ai-context", "roadmap-plans.md")),
                ("history/releases.md (v0.6.0)", Path.Join(AiContext, "history"), ReleaseEntry()),
                ("history/releases.md (v0.5.0)", Path.Join(AiContext, "history"), ReleaseEntry050()),
                ("history/releases.md (v0.4.0)", Path.Join(AiContext, "history"), ReleaseEntry040()),
                ("§GG", Path.Join(AiContext, "history", "validation"), Record()),
                ("§GH", Path.Join(AiContext, "history", "validation"), RecordGH()),
                ("§GI", Path.Join(AiContext, "history", "validation"), RecordGI()),
                ("§GJ", Path.Join(AiContext, "history", "validation"), RecordGJ()),
                ("§GK", Path.Join(AiContext, "history", "validation"), RecordGK()),
                ("§GL", Path.Join(AiContext, "history", "validation"), RecordGL()),
                ("§GM", Path.Join(AiContext, "history", "validation"), RecordGM()),
                ("v0.6.1-plan.md", AiContext, Read("docs", "ai-context", "v0.6.1-plan.md")),
                ("unraid-ca-plan.md", AiContext, Read("docs", "ai-context", "unraid-ca-plan.md")),
                ("§FY", Path.Join(AiContext, "history", "validation"), Record050()),
                ("§FM", Path.Join(AiContext, "history", "validation"), Record040()),
            };
            var Found = new List<string>();
            foreach ((string Name, string Folder, string Text) in Texts)
            {
                foreach (Match Link in Regex.Matches(Text, @"\]\(([^)\s#]+)(#[^)\s]*)?\)"))
                {
                    string Target = Link.Groups[1].Value;
                    if (Regex.IsMatch(Target, "^[a-z]+:", RegexOptions.IgnoreCase)) { continue; }
                    if (!File.Exists(Path.GetFullPath(Path.Join(Folder, Target))) && !Directory.Exists(Path.GetFullPath(Path.Join(Folder, Target)))) { Found.Add(Name + ": a link to nothing: " + Target); }
                }
                Found.AddRange(Regex.Matches(Text, @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b").Select(M => Name + ": an address: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"\b(ghp|gho|ghs|github_pat)_[A-Za-z0-9_]{10,}|\bBearer [A-Za-z0-9._-]{10,}|-----BEGIN").Select(M => Name + ": a secret: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"/home/[a-z]+/|[A-Z]:\\Users\\|\.local/share/Campertron|CampertronConfig/[A-Za-z]").Select(M => Name + ": a user's folder: " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }
    }
}
