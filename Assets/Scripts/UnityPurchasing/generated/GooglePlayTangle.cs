// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("anNUIaonL5hNaH73KjN95RD6esyEHVRtDIfKymKdyK5Mi7LQMG23eHAm/7lcsjonXiZ5lQnEmv4qZYfaSvEGVR8moUNx4eEw6MZWzDdsHM1FvCJaAiA3qm4kVDTTNtzuu4sbSN3jDlzUtX5sqm5a41lDRVRtDlC37IymI9x/JhfBSKhKcMIZ8mr1Ui9t7uDv323u5e1t7u7vcPGczmgRUd9t7s3f4unmxWmnaRji7u7u6u/sNMITFnv5xM405TQKw0lLCAIoLZq3TRa9cUmaAsCQx+kZlQGOUNcB9t7u06PPImI3K9OZb/GZfrvhVa2T0SvdpM217+SNz7VbEYRZW5NKlzI4bYHJO2xJvjhwMTn/6DGGtlcegOmcszqxNkBJDu3s7u/u");
        private static int[] order = new int[] { 3,4,7,10,8,7,12,8,10,11,11,12,12,13,14 };
        private static int key = 239;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
