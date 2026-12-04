using UnityEngine;
using System;
using System.IO.Ports;
using System.Threading;

public class ArduinoSerialReader : MonoBehaviour
{
    [Header("Serial Settings")]
    public string portName = "COM6";
    public int baudRate = 115200;

    [Header("Sensor Values")]
    public float steering;
    public float brakeLeft;
    public float brakeRight;

    private SerialPort serialPort;
    private Thread readThread;
    private bool isRunning = false;

    private readonly object dataLock = new object();

    void Start()
    {
        try
        {
            serialPort = new SerialPort(portName, baudRate);
            serialPort.ReadTimeout = 100;
            serialPort.Open();

            isRunning = true;
            readThread = new Thread(ReadSerialData);
            readThread.Start();

            Debug.Log("Arduino connected on " + portName);
        }
        catch (Exception e)
        {
            Debug.LogError("Arduino connection failed: " + e.Message);
        }
    }

    void ReadSerialData()
    {
        while (isRunning && serialPort != null && serialPort.IsOpen)
        {
            try
            {
                string line = serialPort.ReadLine();
                string[] values = line.Split(',');

                if (values.Length == 3)
                {
                    float s = float.Parse(
                        values[0].Split(':')[1],
                        System.Globalization.CultureInfo.InvariantCulture);

                    float bl = float.Parse(
                        values[1].Split(':')[1],
                        System.Globalization.CultureInfo.InvariantCulture);

                    float br = float.Parse(
                        values[2].Split(':')[1],
                        System.Globalization.CultureInfo.InvariantCulture);

                    lock (dataLock)
                    {
                        steering = s;
                        brakeLeft = bl;
                        brakeRight = br;
                    }
                }
            }
            catch (TimeoutException) { }
            catch (Exception e)
            {
                Debug.LogWarning("Serial read error: " + e.Message);
            }
        }
    }

    void Update()
    {
        lock (dataLock)
        {
            Debug.Log(
                $"Steering: {steering:F1} | " +
                $"Brake Left: {brakeLeft:F1} | " +
                $"Brake Right: {brakeRight:F1}"
            );
        }
    }

    void OnDestroy()
    {
        isRunning = false;

        if (readThread != null && readThread.IsAlive)
            readThread.Join(500);

        if (serialPort != null && serialPort.IsOpen)
            serialPort.Close();
    }
}