namespace CampertronLibrary.function.Transfer.Beam.SelfTest
{
    // Beam protocol 1's known-answer vectors for the release self-test (Beam's native validation, TD-73): the values the tests'
    // BeamVectors.cs holds, which beam-vectors.py calculates independently (Python's standard library, P-256, AES-256-GCM and
    // HKDF written out), copied here byte for byte (BeamSelfTestTests compares every one with the tests' copy). Every input is
    // fixed and synthetic (the script states each one): no real code, key, secret or setting. They are used only to compare the
    // production functions' answers, never as a session's nonce, key pair or code.
    internal static class BeamSelfTestVectors
    {
        internal const int PackageLimit = 1048576;
        internal const string EnteredCode = "test-cde2 3456";
        internal const string Code = "TESTCDE23456";
        internal static byte[] SenderPrivateKey => Convert.FromHexString("289705e5af26cca6742d045bcbfaf3d5fd0d812bdeb872a1c9cfd4d66f6c8b69");
        internal static byte[] SenderPublicKey => Convert.FromHexString("04f5046dc49fabc0f283d31e2cd20102b0ce308d10b3ea0ce79aa12d910702c6f7d80c7d590e76de068a87a2967b4b1f6a06c517e8199cbef6ac9e590477630875");
        internal static byte[] ReceiverPrivateKey => Convert.FromHexString("eaf421451156efd083d2388028244691bdf825ab12a2bddff967e011de393474");
        internal static byte[] ReceiverPublicKey => Convert.FromHexString("04eda41ce46437ad9efd8ce33ac267aa315f7c630814a214dda7fa64ef44973887a503977e38095e4177b036e940f876ffdd9630ab342c2dfcfd8f15914cf3122a");
        internal static byte[] SenderNonce => Convert.FromHexString("b57120ba9b6c31890c3d5fc2e4d21c973976783eba002169068ba236131b48a5");
        internal static byte[] ReceiverNonce => Convert.FromHexString("3a471c8e6566421c69b933dd1152dad45a2fe9503bb062a142e721cc9e0c3b45");
        internal static byte[] Package => Convert.FromHexString("43616d70657274726f6e204265616d207465737420766563746f723a20612073796e746865746963207061636b6167652c206e6f7420612073657474696e6773207061636b6167652e0a");
        internal static byte[] Hello => Convert.FromHexString("43414d50455254524f4e2d4245414d00010001b57120ba9b6c31890c3d5fc2e4d21c973976783eba002169068ba236131b48a504f5046dc49fabc0f283d31e2cd20102b0ce308d10b3ea0ce79aa12d910702c6f7d80c7d590e76de068a87a2967b4b1f6a06c517e8199cbef6ac9e590477630875");
        internal static byte[] Welcome => Convert.FromHexString("00013a471c8e6566421c69b933dd1152dad45a2fe9503bb062a142e721cc9e0c3b4504eda41ce46437ad9efd8ce33ac267aa315f7c630814a214dda7fa64ef44973887a503977e38095e4177b036e940f876ffdd9630ab342c2dfcfd8f15914cf3122a00100000");
        internal static byte[] Transcript => Convert.FromHexString("43616d70657274726f6e204265616d2031207472616e736372697074000101000173656e646572b57120ba9b6c31890c3d5fc2e4d21c973976783eba002169068ba236131b48a504f5046dc49fabc0f283d31e2cd20102b0ce308d10b3ea0ce79aa12d910702c6f7d80c7d590e76de068a87a2967b4b1f6a06c517e8199cbef6ac9e59047763087572656365697665723a471c8e6566421c69b933dd1152dad45a2fe9503bb062a142e721cc9e0c3b4504eda41ce46437ad9efd8ce33ac267aa315f7c630814a214dda7fa64ef44973887a503977e38095e4177b036e940f876ffdd9630ab342c2dfcfd8f15914cf3122a00100000");
        internal static byte[] SessionId => Convert.FromHexString("1f55a4246bbb39e5addcdc38bbaa798d0fe9c20a6e7b4707f407ec3d38435c14");
        internal static byte[] CodeSalt => Convert.FromHexString("909422c1261e23c3e31ced46176b38731cef380758387a94a8b66f124d1bb952");
        internal static byte[] CodeKey => Convert.FromHexString("0cba436a0bff9b9ab3a20739e0794e8d98947fa5ed1666d30546d899f3e53f48");
        internal static byte[] Z => Convert.FromHexString("4a367c39765e02574587d0856e6fed469dac784a9a2e00ab514f16baa2b33575");
        internal static byte[] SenderProofKey => Convert.FromHexString("7ae70d1dc58aa7af56f7a00f060dc1b4a7862a62718785a19b722cf0aac9f422");
        internal static byte[] ReceiverProofKey => Convert.FromHexString("66bcf51f42ac4c30a692d0fc679b67f83be0f89742250da88669e6dd02ca512a");
        internal static byte[] SenderRecordKey => Convert.FromHexString("ea6138c2352cddab0bbfe8592faea6ba44924aa2cbfc1513e64b54ee0b1e4cef");
        internal static byte[] ReceiverRecordKey => Convert.FromHexString("d05296970d0e061a84460371b91ec1021ece034164b68562668bf45216d518ce");
        internal static byte[] PackageKey => Convert.FromHexString("4391793c66cbc74aeb3153d26adfbe748fc7d1068be9e806613e7901e254e87f");
        internal static byte[] SenderProof => Convert.FromHexString("510eee10d8b69f3f8ea851a52dc8fb042d2ecb6a4d1d8d0b3cfacee03231fbc9");
        internal static byte[] ReceiverProof => Convert.FromHexString("aad969fde8d16884c763c12bd9c3585bcfce2292363351e612c29a3787f0a81a");
        internal static byte[] PackageRecord => Convert.FromHexString("f513cbf249859bc0c4bde7b0f8a479da0d53dcaee3cf06a3fe43972c41100b5786abdedd9024358de2fabc6ff9cb99507b514fe2b27f20fdd4e725b125bb95493b83fc1ac736333e79d9b42120ac0da6f144eefb50773373b62c");
        internal static byte[] PackageHash => Convert.FromHexString("690753da56594067ce2f5249a780bd2c3ba71a190278843bd7e6df424f4e1735");
        internal static byte[] Receipt => Convert.FromHexString("01690753da56594067ce2f5249a780bd2c3ba71a190278843bd7e6df424f4e1735");
        internal static byte[] ReceiptRecord => Convert.FromHexString("05d8aac838cef36275a1f45cac2dcf3a0434c8df9e86675b1e52b25fcf6a677a5da6778002e303ed32b867d4316c749296");
        internal static byte[] SmallXPoint => Convert.FromHexString("040000000000000000000000000000000000000000000000000000000000000005459243b9aa581806fe913bce99817ade11ca503c64d9a3c533415c083248fbcc");
        internal static byte[] SmallXPointAliased => Convert.FromHexString("04ffffffff00000001000000000000000000000001000000000000000000000004459243b9aa581806fe913bce99817ade11ca503c64d9a3c533415c083248fbcc");
    }
}
