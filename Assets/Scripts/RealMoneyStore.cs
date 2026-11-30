using System;
using UnityEngine;

// Real-money purchases.
//
// NOT CONNECTED TO A REAL STORE YET. In the editor and in Development builds
// every purchase succeeds for free (test mode) so the shop can be tried out.
// In release builds purchases are refused until a store is connected.
//
// To sell for real:
//   1. Package Manager > install "In-App Purchasing" (Unity IAP)
//   2. Create the products in Google Play Console / App Store Connect,
//      using each Cosmetic's "Product Id"
//   3. Replace the body of Buy() with the Unity IAP purchase call and
//      call done(true, ...) from its purchase-succeeded callback
public static class RealMoneyStore
{
    public static bool TestMode => Application.isEditor || Debug.isDebugBuild;

    public static void Buy(Cosmetic item, Action<bool, string> done)
    {
        if (TestMode)
        {
            Debug.Log("[TEST PURCHASE] " + item.productId + " (" + item.realPrice + ") - no money was charged.");
            done(true, "UNLOCKED (TEST MODE: NO MONEY CHARGED)");
            return;
        }

        done(false, "STORE NOT AVAILABLE YET");
    }
}
