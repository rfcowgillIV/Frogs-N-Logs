// FrogsCloudTests.cs (added Dec 2026): play tests for cloud save (CloudSave.cs), with a pretend cloud
// and one game pretending to be two devices.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FrogsNLogs.Tests
{
    public partial class FrogsPlayTests
    {
        private static object NewCloud() { return Activator.CreateInstance(GameType("CloudPretend")); }
        private static object Cloud
        {
            get { return GetStatic("CloudSave", "Store"); }
            set { GameType("CloudSave").GetField("Store").SetValue(null, value); }
        }
        private static string CloudMood { get { return GetStaticProp("CloudSave", "State").ToString(); } }
        private static void CloudDo(string what) { GameType("CloudSave").GetMethod(what).Invoke(null, null); }
        private static int Kept(string key) { return PlayerPrefs.GetInt("FNL." + key, 0); }

        // Everything a "device" remembers, so the game can go back to being the other one.
        private static readonly string[] Numbers =
        {
            "wallet", "lifetimeFlies", "stuns", "tongueCatches", "buddyChases", "best.1", "reached.Medium", "stars2.Medium", "stars8.Medium",
            "shop.speed", "ach.first", "ach.shopper", "cloud.on", "cloud.others.wallet", "cloud.others.lifetimeFlies", "cloud.others.stuns",
            "cloud.others.tongueCatches", "cloud.others.buddyChases", "tutorial",
        };
        private static readonly string[] Words = { "cloud.device", "cloud.book", "cloud.seen", "skin", "hat", "helper" };

        private static Dictionary<string, object> PutAway()
        {
            var kept = new Dictionary<string, object>();
            foreach (string k in Numbers) if (PlayerPrefs.HasKey("FNL." + k)) kept[k] = PlayerPrefs.GetInt("FNL." + k);
            foreach (string k in Words) if (PlayerPrefs.HasKey("FNL." + k)) kept[k] = PlayerPrefs.GetString("FNL." + k);
            return kept;
        }

        private static void PickUp(Dictionary<string, object> kept, object cloud)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt("FNL.tutorial", 1);
            foreach (var k in kept)
                if (k.Value is int) PlayerPrefs.SetInt("FNL." + k.Key, (int)k.Value); else PlayerPrefs.SetString("FNL." + k.Key, (string)k.Value);
            Cloud = cloud;
        }

        private IEnumerator CloudSaves(string what)
        {
            int before = (int)GetField(Cloud, "Saves");
            CloudDo("SaveNow");
            yield return null;
            yield return WaitFor(() => CloudMood == "Safe", 10f);
            Assert.AreEqual("Safe", CloudMood, what);
            Assert.GreaterOrEqual((int)GetField(Cloud, "Saves"), before, what);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator T67_CloudSaveKeepsDevicesTogether()
        {
            yield return LoadLevel();
            object was = Cloud;
            var pages = (IDictionary)GetStatic("CloudPretend", "Pages");
            pages.Clear();
            try
            {
                // ---- the iMac: 300 flies, some stars, and cloud save on ----
                object mac = NewCloud(), pad = NewCloud();
                PickUp(new Dictionary<string, object> { { "wallet", 300 }, { "lifetimeFlies", 300 }, { "reached.Medium", 9 }, { "stars8.Medium", 3 }, { "best.1", 40 } }, mac);
                yield return new WaitForSecondsRealtime(4f);
                Assert.AreEqual(0, pages.Count, "Nothing goes anywhere until it's turned on");
                object ui = FrogsUIObject;
                ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
                ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Game" });
                yield return null; yield return null;
                yield return Screenshot("C1-cloud-off");
                FindButton("Turn on cloud save").onClick.Invoke();
                yield return WaitFor(() => CloudMood == "Safe", 10f);
                Assert.AreEqual("Safe", CloudMood, "Turns on");
                Assert.AreEqual(1, pages.Count, "There's a page in the cloud");
                yield return null; yield return null;
                yield return Screenshot("C2-cloud-on");

                // Buying something: it stays bought, and it stays paid for.
                Assert.IsTrue((bool)GameType("Shop").GetMethod("TryBuy").Invoke(null, new object[] { "speed" }), "Buys Speedy legs");
                int left = Kept("wallet");
                Assert.Less(left, 300);
                yield return WaitFor(() => (int)GetField(mac, "Saves") >= 2, 12f);
                Assert.GreaterOrEqual((int)GetField(mac, "Saves"), 2, "Saves by itself soon after");
                yield return CloudSaves("And again");
                Assert.AreEqual(left, Kept("wallet"), "No refunds");
                var onMac = PutAway();

                // ---- the iPad: a new device with 20 flies of its own ----
                PickUp(new Dictionary<string, object> { { "wallet", 20 }, { "lifetimeFlies", 20 }, { "stars2.Medium", 2 } }, pad);
                CloudDo("TurnOff");
                yield return null;
                FindButton("It's on another device").onClick.Invoke();
                yield return WaitFor(() => CloudMood == "Asking", 10f);
                string code = (string)GetStaticProp("CloudSave", "Code");
                Assert.IsFalse(string.IsNullOrEmpty(code), "Shows a code");
                yield return null; yield return null;
                yield return Screenshot("C3-cloud-code");
                yield return new WaitForSecondsRealtime(6f);
                Assert.AreEqual("Asking", CloudMood, "Waits for the other device");
                Assert.AreEqual(20, Kept("wallet"), "Nothing has happened yet");
                var yes = (System.Threading.Tasks.Task)mac.GetType().GetMethod("Accept").Invoke(mac, new object[] { code }); // (typed in on the iMac)
                yield return WaitFor(() => yes.IsCompleted, 5f);
                yield return WaitFor(() => CloudMood == "Safe", 15f);
                Assert.AreEqual("Safe", CloudMood, "The iPad's in");
                Assert.AreEqual(left, Kept("wallet"), "The best of both wallets");
                Assert.AreEqual(3, Kept("stars8.Medium"), "Chapter 2's stars come too");
                Assert.AreEqual(2, Kept("stars2.Medium"), "...and the iPad keeps its own");
                Assert.AreEqual(1, Kept("shop.speed"), "Speedy legs too");
                Assert.AreEqual(1, pages.Count, "One player, two devices");

                // Both play with no internet: 30 flies here, 7 there, and a hat... all of it counts.
                SetOn(pad, "Unplugged", true);
                GameType("Shop").GetMethod("Earn").Invoke(null, new object[] { 30 });
                CloudDo("SaveNow");
                yield return WaitFor(() => CloudMood == "Offline", 10f);
                Assert.AreEqual("Offline", CloudMood, "Says so when it can't be reached");
                Assert.AreEqual(left + 30, Kept("wallet"), "Still kept here");
                var onPad = PutAway();

                PickUp(onMac, mac);
                GameType("Shop").GetMethod("Earn").Invoke(null, new object[] { 7 });
                yield return CloudSaves("The iMac saves");
                Assert.AreEqual(left + 7, Kept("wallet"));
                onMac = PutAway();

                SetOn(pad, "Unplugged", false);
                PickUp(onPad, pad);
                yield return CloudSaves("The iPad's back online");
                Assert.AreEqual(left + 37, Kept("wallet"), "Everyone's flies add up");
                Assert.AreEqual(337, Kept("lifetimeFlies"), "...and flies eaten in all");
                onPad = PutAway();

                // The iMac saves at the very moment the iPad does.
                PickUp(onMac, mac);
                yield return CloudSaves("The iMac hears about it");
                Assert.AreEqual(left + 37, Kept("wallet"));
                GameType("Shop").GetMethod("Earn").Invoke(null, new object[] { 5 });
                SetOn(mac, "BeforeSave", (Action)(() =>
                {
                    string who = pages.Keys.Cast<string>().First();
                    object page = pages[who];
                    page.GetType().GetField("Mark").SetValue(page, "someone else");
                    pages[who] = page;
                }));
                yield return CloudSaves("Has another go");
                Assert.AreEqual(left + 42, Kept("wallet"), "Nothing counted twice");
                onMac = PutAway();

                // A cloud save from a newer version of the game is left well alone.
                string player = pages.Keys.Cast<string>().First();
                object future = pages[player];
                string good = (string)future.GetType().GetField("Text").GetValue(future);
                future.GetType().GetField("Text").SetValue(future, good.Replace("\"version\":1", "\"version\":2"));
                pages[player] = future;
                CloudDo("SaveNow");
                yield return WaitFor(() => CloudMood == "TooOld", 10f);
                Assert.AreEqual("TooOld", CloudMood);
                StringAssert.Contains("\"version\":2", (string)pages[player].GetType().GetField("Text").GetValue(pages[player]), "Not touched");
                future.GetType().GetField("Text").SetValue(future, good);
                pages[player] = future;
                yield return CloudSaves("Back to normal");

                // Delete it: gone from the cloud, still here.
                int had = Kept("wallet");
                FindButton("Delete from cloud").onClick.Invoke();
                yield return null;
                Assert.AreEqual(1, pages.Count, "Asks first");
                FindButton("Really delete it?").onClick.Invoke();
                yield return WaitFor(() => pages.Count == 0, 5f);
                yield return null;
                Assert.AreEqual(0, pages.Count, "Gone");
                Assert.AreEqual("Off", CloudMood);
                Assert.AreEqual(had, Kept("wallet"), "The iMac keeps its own progress");
            }
            finally
            {
                CloudDo("TurnOff");
                Cloud = was;
                PlayerPrefs.DeleteAll();
            }
        }

        // The line friends play over (OnlineLine.cs), from this computer to itself.
        [UnityTest, Timeout(60000)]
        public IEnumerator T68_LineBetweenFriends()
        {
            Type lineType = GameType("NetLine");
            object host = null, guest = null;
            var hostHeard = new List<byte[]>();
            var guestHeard = new List<byte[]>();
            var joined = new List<int>();
            var left = new List<int>();
            bool lost = false;
            Action<int, byte[], int> onHost = (from, data, length) => hostHeard.Add(data.Take(length).ToArray());
            Action<int, byte[], int> onGuest = (from, data, length) => guestHeard.Add(data.Take(length).ToArray());
            try
            {
                host = lineType.GetMethod("Next").Invoke(null, new object[] { true, (ushort)7841 });
                lineType.GetEvent("Heard").AddEventHandler(host, onHost);
                lineType.GetEvent("Joined").AddEventHandler(host, (Action<int>)(who => joined.Add(who)));
                lineType.GetEvent("Left").AddEventHandler(host, (Action<int>)(who => left.Add(who)));
                guest = lineType.GetMethod("Next").Invoke(null, new object[] { false, (ushort)7841 });
                lineType.GetEvent("Heard").AddEventHandler(guest, onGuest);
                lineType.GetEvent("Lost").AddEventHandler(guest, (Action)(() => lost = true));
                yield return WaitFor(() => joined.Count > 0 && (bool)lineType.GetProperty("Open").GetValue(guest), 10f);
                Assert.AreEqual(1, joined.Count, "Someone joins");

                MethodInfo send = lineType.GetMethod("Send");
                byte[] small = { 1, 2, 3 }, big = Enumerable.Range(0, 30000).Select(i => (byte)(i * 7)).ToArray();
                send.Invoke(guest, new object[] { 0, small, 3, false });
                send.Invoke(host, new object[] { -1, big, big.Length, true });
                send.Invoke(host, new object[] { joined[0], small, 2, true });
                yield return WaitFor(() => hostHeard.Count >= 1 && guestHeard.Count >= 2, 10f);
                CollectionAssert.AreEqual(small, hostHeard[0], "The host hears the guest");
                CollectionAssert.AreEqual(big, guestHeard[0], "A long message arrives whole");
                CollectionAssert.AreEqual(new byte[] { 1, 2 }, guestHeard[1], "...and in order");

                lineType.GetMethod("Close").Invoke(guest, null);
                yield return WaitFor(() => left.Count > 0, 10f);
                Assert.AreEqual(1, left.Count, "The host hears them hang up");
                Assert.IsFalse(lost, "Hanging up isn't being cut off");
            }
            finally
            {
                if (guest != null) lineType.GetMethod("Close").Invoke(guest, null);
                if (host != null) lineType.GetMethod("Close").Invoke(host, null);
            }
            yield return new WaitForSecondsRealtime(0.8f);
        }
    }
}
