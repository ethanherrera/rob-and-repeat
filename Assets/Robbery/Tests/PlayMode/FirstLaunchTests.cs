using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public class FirstLaunchTests
    {
        [UnityTest]
        public IEnumerator CleanInstallHasOnlyNewGameUntilManualSave()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"));
            var field=typeof(GameSession).GetField("manager",BindingFlags.Static|BindingFlags.NonPublic);
            var original=field.GetValue(null);
            var choices=typeof(Robbery).GetField("titleChoices",BindingFlags.Instance|BindingFlags.NonPublic);
            string[] Menu()
            {
                var menu=UnityEngine.Object.FindAnyObjectByType<Robbery>();
                var entries=(Array)choices.GetValue(menu);
                var result=new string[entries.Length];
                for(int i=0;i<result.Length;i++) result[i]=entries.GetValue(i).ToString();
                return result;
            }
            try
            {
                var saves=new SaveManager(path);
                field.SetValue(null,saves);
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Assert.AreEqual("NewGame",Menu()[0]);
                CollectionAssert.DoesNotContain(Menu(),"LoadGame");
                var career=GameSaveData.NewCareer();
                for(int i=1;i<=SaveManager.SlotCount;i++) Assert.IsNull(saves.Inspect(i).Data);
                Assert.IsTrue(saves.TrySave(career));
                field.SetValue(null,new SaveManager(path));
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                CollectionAssert.Contains(Menu(),"LoadGame");
            }
            finally
            {
                field.SetValue(null,original);
                if (Directory.Exists(path)) Directory.Delete(path,true);
            }
        }
    }
}
