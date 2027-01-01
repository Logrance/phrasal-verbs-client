using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Dunes.Game
{
    /// <summary>
    /// Plays the whole story by itself, to test a build. Start the app with "-autoplay FOLDER": it
    /// runs the whole route to everyone in turn, types one wrong answer and then the right ones, saves screenshots
    /// in the folder, and quits. Without that argument it does nothing.
    /// </summary>
    [RequireComponent(typeof(LevelController))]
    public class Autoplay : MonoBehaviour
    {
        string folder;
        int shots;

        IEnumerator Start()
        {
            var words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, "-autoplay");
            if (at < 0 || at + 1 >= words.Length) yield break;
            folder = words[at + 1];
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;

            var level = GetComponent<LevelController>();
            yield return new WaitForSeconds(1f);
            yield return Shoot("intro");
            level.StartWalking();
            for (int i = 0; i < level.people.Length; i++)
            {
                string name = level.people[i].name;
                yield return new WaitUntil(() => level.CanWalk);
                yield return new WaitForSeconds(1.2f);
                yield return Shoot("before-" + name);
                float started = Time.time;
                while (!level.NextIsInReach && Time.time - started < 90f)
                {
                    level.player.RunTowards(level.NextPlace());
                    yield return null;
                }
                if (level.NextIsInReach) Debug.Log("Autoplay: reached " + name + " in " + (Time.time - started).ToString("0") + " s");
                else
                {
                    Debug.LogError("Autoplay: stuck at " + level.player.transform.position + " on the way to " + name);
                    yield return Shoot("stuck-" + name);
                    level.StandNear(i);
                    yield return null;
                }
                level.StartTalking();
                yield return new WaitForSeconds(2f);
                level.Type("hello");
                yield return Shoot("talking-" + name);
                level.TypeModelAnswer();
                level.TypeModelAnswer();
                yield return new WaitForSeconds(0.3f);
                yield return Shoot("closing-" + name);
                level.LeaveConversation();
                if (name == "Lea")
                {
                    yield return new WaitForSeconds(7f);
                    yield return Shoot("ride-early");
                    yield return new WaitForSeconds(10f);
                    yield return Shoot("ride-top");
                }
                if (name == "Malik")
                    for (int k = 0; k < 4; k++)
                    {
                        yield return new WaitForSeconds(3.5f);
                        yield return Shoot("take-off-" + k);
                    }
            }
            yield return new WaitForSeconds(7f);
            yield return Shoot("summary");
            Debug.Log("Autoplay: finished the story");
            Application.Quit();
        }

        IEnumerator Shoot(string name)
        {
            shots++;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, shots.ToString("00") + "-" + name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
