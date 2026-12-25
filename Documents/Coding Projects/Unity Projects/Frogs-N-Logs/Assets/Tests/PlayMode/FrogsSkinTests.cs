using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FrogsNLogs.Tests
{
    // Dec 2026: the patterned frogs (tools/storybook/coats.py) and the picture shop (FrogsUISkins.cs).
    public partial class FrogsPlayTests
    {
        private static Mesh BodyMesh(int frog)
        {
            Component model = Body(frog).GetComponentInChildren(GameType("StorybookFrog"), true);
            return model.transform.Find("Rig/Body").GetComponent<MeshFilter>().sharedMesh;
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator T73_PatternedFrogs()
        {
            wants.Clear();
            var before = new Dictionary<string, object>();
            foreach (string k in new[] { "skin", "hat" }) if (PlayerPrefs.HasKey("FNL." + k)) before[k] = PlayerPrefs.GetString("FNL." + k);
            int wallet = PlayerPrefs.GetInt("FNL.wallet", 0);
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            yield return StartGame();
            KeepFrogSafe(3000f);
            Type shop = GameType("Shop");
            Action<string> wear = id => shop.GetMethod("Equip").Invoke(null, new object[] { id });
            Func<string, bool> owns = id => (bool)shop.GetMethod("Owns").Invoke(null, new object[] { id });
            wear("hat.none");
            wear("skin.classic");
            yield return null;
            yield return new WaitForSeconds(3f); // (the camera's still coming down from the start screen)
            Transform f = Body(0);
            Mesh green = BodyMesh(0);

            var skins = new List<string>();
            var coats = new List<string>();
            foreach (object item in (Array)GetStatic("Shop", "Items"))
            {
                if ((string)GetField(item, "group") != "skin") continue;
                string id = (string)GetField(item, "id"), coat = (string)GetField(item, "coat");
                skins.Add(id);
                if (coat != null) coats.Add(id);
                Want(Resources.Load<Texture2D>("Storybook/Skins/" + id.Substring(5)) != null, id + " has no picture");
            }
            Want(coats.Count == 10, "Ten patterned frogs, not " + coats.Count);

            // Buying one.
            foreach (string id in coats) PlayerPrefs.DeleteKey("FNL.shop." + id);
            PlayerPrefs.SetInt("FNL.wallet", 79);
            Want(!Buy("skin.bee"), "79 flies isn't enough for a Bumblebee frog");
            PlayerPrefs.SetInt("FNL.wallet", 5000);
            var seen = new HashSet<Mesh> { green };
            foreach (string id in coats)
            {
                Want(Buy(id) && owns(id), "Couldn't buy " + id);
                SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
                yield return null;
                yield return null;
                Want((string)GetStaticProp("Shop", "EquippedSkin") == id, "A new frog goes on straight away: " + id);
                Mesh now = BodyMesh(0);
                Want(seen.Add(now), id + " looks like another one");
                Want(now.vertexCount == green.vertexCount, id + " has lost some of itself");
                yield return CloseUp("Q1-" + id.Substring(5), f.position + f.forward * 2.9f + f.right * 1.7f + Vector3.up * 1.5f, f.position + Vector3.up * 0.5f);
            }
            yield return CloseUp("Q2-galaxy-back", f.position - f.forward * 2.4f + f.right * 1.8f + Vector3.up * 2.4f, f.position + Vector3.up * 0.4f);

            // The one-colour frogs (and their cheeks), and back to green again.
            foreach (string id in new[] { "skin.pink", "skin.gold", "skin.blue" })
            {
                PlayerPrefs.SetInt("FNL.shop." + id, 1);
                wear(id);
                SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
                yield return null;
                yield return null;
                yield return CloseUp("Q3-" + id.Substring(5), f.position + f.forward * 2.9f + f.right * 1.7f + Vector3.up * 1.5f, f.position + Vector3.up * 0.5f);
            }
            wear("skin.classic");
            yield return null;
            Want(BodyMesh(0) == green, "Green should be his own green again");

            // The 2017 frog can't wear a pattern, but he mustn't mind. And Biscuit's frog keeps his on.
            wear("skin.koi");
            foreach (string who in new[] { "Frog2017", "Biscuit", "Frog" })
            {
                SetStaticProp("Heroes", "Picked", System.Enum.Parse(GameType("Hero"), who));
                yield return new WaitForSeconds(0.3f);
            }
            Want(BodyMesh(0) != green, "He should still have his koi coat on");

            // It travels in a save code.
            string code = (string)GameType("SaveTransfer").GetMethod("MakeCode").Invoke(null, null);
            PlayerPrefs.DeleteKey("FNL.shop.skin.koi");
            PlayerPrefs.SetString("FNL.skin", "skin.classic");
            object[] load = { code, null };
            Want((bool)GameType("SaveTransfer").GetMethod("TryLoad").Invoke(null, load), "The save code should load: " + load[1]);
            Want(owns("skin.koi") && (string)GetStaticProp("Shop", "EquippedSkin") == "skin.koi", "The koi coat should come along in the save code");

            // The picture shop.
            foreach (string id in new[] { "skin.patch", "skin.galaxy", "skin.shadow" }) PlayerPrefs.DeleteKey("FNL.shop." + id);
            PlayerPrefs.SetInt("FNL.wallet", 160);
            shop.GetMethod("NotifyChanged").Invoke(null, null);
            FrogsUIObject.GetType().GetMethod("OpenMenu").Invoke(FrogsUIObject, new object[] { true });
            UiDo("ShowTab", "Shop");
            yield return null;
            GameObject title = GameObject.Find("Skins Title");
            Want(title != null, "The shop should have a page of frogs");
            var scroll = title.GetComponentInParent<ScrollRect>();
            Canvas.ForceUpdateCanvases();
            float room = scroll.content.rect.height - ((RectTransform)scroll.content.parent).rect.height;
            float down = -((RectTransform)title.transform).anchoredPosition.y - 30f;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - down / Mathf.Max(room, 1f));
            yield return null;
            yield return Screenshot("Q4-shop-frogs");
            yield return PhoneShot("Q4p-shop-frogs");
            Func<string, string> says = id => GameObject.Find("Skin Button " + id).GetComponentInChildren<Text>().text;
            Want(says("skin.koi") == "Wearing" && says("skin.bee") == "Wear" && says("skin.galaxy") == "Buy 250", "The buttons should say what they do: " + says("skin.koi") + ", " + says("skin.bee") + ", " + says("skin.galaxy"));
            GameObject.Find("Skin Button skin.bee").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Want(says("skin.bee") == "Wearing" && says("skin.koi") == "Wear", "Tapping one should put it on");
            GameObject.Find("Skin Button skin.galaxy").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Want(!owns("skin.galaxy"), "160 flies won't buy a galaxy");
            GameObject.Find("Skin Button skin.patch").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Want(owns("skin.patch") && PlayerPrefs.GetInt("FNL.wallet") == 10, "The patchwork frog costs 150");

            // Everything else has a picture too, and the words next to it fit.
            MethodInfo picture = FrogsUIObject.GetType().GetMethod("ShopPicture", BindingFlags.NonPublic | BindingFlags.Static);
            foreach (object item in (Array)GetStatic("Shop", "Items"))
                Want(picture.Invoke(null, new[] { item }) != null, "No picture of " + GetField(item, "id"));
            scroll.verticalNormalizedPosition = 1f;
            yield return null;
            yield return Screenshot("Q6-shop-things");
            var earned = new List<string>();
            foreach (object a in (Array)GetStatic("Achievements", "All"))
            {
                string key = "FNL.ach." + ((string[])a)[0];
                if (PlayerPrefs.GetInt(key, 0) == 0) earned.Add(((string[])a)[0]);
            }
            for (int go = 0; go < 2; go++)
            {
                if (go == 1) GameType("Cheats").GetMethod("UnlockAllAchievements").Invoke(null, null);
                shop.GetMethod("NotifyChanged").Invoke(null, null);
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach (string grid in new[] { "Shop Items", "Reward Items" })
                    foreach (Transform cell in GameObject.Find(grid).transform)
                    {
                        Text words = cell.GetComponentInChildren<Text>();
                        float needs = words.preferredHeight, has = ((RectTransform)cell).rect.height;
                        Want(needs <= has + 1f, cell.name + " doesn't fit its row: " + needs.ToString("0") + " in " + has.ToString("0"));
                        float wide = words.preferredWidth, room2 = words.rectTransform.rect.width;
                        Want(grid != "Shop Items" || wide <= room2 + 5f, cell.name + " runs into its button: " + wide.ToString("0") + " in " + room2.ToString("0"));
                        Want(cell.Find("Picture") != null, cell.name + " has no picture");
                    }
                GameObject rewards = GameObject.Find("Rewards Title");
                scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - (-((RectTransform)rewards.transform).anchoredPosition.y - 30f) / Mathf.Max(room, 1f));
                yield return null;
                yield return Screenshot(go == 0 ? "Q7-rewards-mystery" : "Q7-rewards");
                scroll.verticalNormalizedPosition = 0f;
                yield return null;
                yield return Screenshot(go == 0 ? "Q8-rewards-mystery" : "Q8-rewards");
            }
            Call(FrogsUIObject, "CloseMenu");

            // Four of them at a party.
            yield return LoadLevel();
            UiDo("OpenPartyHere");
            foreach (string pad in new[] { "LeftKeys", "Robot", "Robot", "Robot" }) Sit(pad);
            yield return null;
            var outfits = (Array)GetStatic("Party", "Outfits");
            var seats = (IList)GetStatic("Party", "Seats");
            string[] dressed = { "Strawberry", "Moo", "Gingerbread", "CandyCane" };
            for (int i = 0; i < 4; i++)
                for (int o = 0; o < outfits.Length; o++)
                    if ((string)GetField(outfits.GetValue(o), "coat") == dressed[i]) seats[i].GetType().GetField("Outfit").SetValue(seats[i], o);
            Tell(TheParty, "DressAll");
            UiDo("RefreshLineUp");
            yield return new WaitForSeconds(1.2f);
            Want(BodyMesh(0) != BodyMesh(1) && BodyMesh(2) != BodyMesh(3), "Everybody in their own coat");
            yield return Screenshot("Q5-lineup");
            yield return PhoneShot("Q5p-lineup");

            // A hat parade.
            string[] parade = { "hat.top", "hat.crown", "hat.beanie", "hat.flowers", "hat.halo", "hat.stars", "hat.lamp", "hat.shell" };
            for (int go = 0; go < 2; go++)
            {
                for (int i = 0; i < 4; i++)
                {
                    seats[i].GetType().GetField("Outfit").SetValue(seats[i], i);
                    seats[i].GetType().GetField("Hat").SetValue(seats[i], parade[go * 4 + i]);
                }
                Tell(TheParty, "DressAll");
                UiDo("RefreshLineUp");
                yield return new WaitForSeconds(0.8f);
                yield return Screenshot("Q9-hats-" + (go + 1));
            }
            Tell(TheParty, "Close");

            foreach (string id in earned) PlayerPrefs.DeleteKey("FNL.ach." + id);
            foreach (string id in coats) PlayerPrefs.DeleteKey("FNL.shop." + id);
            foreach (string id in new[] { "skin.pink", "skin.gold", "skin.blue" }) PlayerPrefs.DeleteKey("FNL.shop." + id);
            foreach (string k in new[] { "skin", "hat" }) if (before.ContainsKey(k)) PlayerPrefs.SetString("FNL." + k, (string)before[k]); else PlayerPrefs.DeleteKey("FNL." + k);
            PlayerPrefs.SetInt("FNL.wallet", wallet);
            PlayerPrefs.Save();
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the patterned frogs isn't right");
        }
    }
}
