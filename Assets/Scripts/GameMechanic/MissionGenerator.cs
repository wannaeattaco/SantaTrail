using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

public class TrainingManager : MonoBehaviour
{
    public void StartTraining()
    {
        UnityEngine.Debug.Log("Starting Full Training System...");

        Task.Run(() =>
        {
            StartArduPilot();
            OpenQGC();
            GenerateMission();
        });
    }

    void StartArduPilot()
    {
        UnityEngine.Debug.Log("Starting ArduPilot...");

        string scriptPath = "/Users/notebook/Unity/DronSim/Assets/Scripts/start_ardupilot.sh";

        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = "osascript";

        psi.Arguments = "-e 'tell application \"Terminal\" to do script \"" + scriptPath + "\"'";

        psi.UseShellExecute = false;

        Process.Start(psi);
    }
    void OpenQGC()
    {
        UnityEngine.Debug.Log("Opening QGroundControl...");

        Process.Start("open", "-a /Applications/QGroundControl.app");

        System.Threading.Thread.Sleep(3000);
    }

    void GenerateMission()
    {
        UnityEngine.Debug.Log("Generating mission...");

        string planPath = Application.dataPath + "/auto_mission.plan";

        if (File.Exists(planPath))
            File.Delete(planPath);

        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = "/usr/bin/python3";
        psi.Arguments = Application.dataPath + "/Scripts/generate_mission.py";
        psi.WorkingDirectory = Application.dataPath;

        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;

        Process.Start(psi);

        // Wait until file exists
        while (!File.Exists(planPath))
        {
            System.Threading.Thread.Sleep(100);
        }

        UnityEngine.Debug.Log("Mission ready!");

        // Open mission in QGC
        // Process.Start("open", "-a /Applications/QGroundControl.app \"" + planPath + "\"");
    }
}