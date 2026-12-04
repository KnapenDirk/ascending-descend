using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class ANTDataReceiver : MonoBehaviour
{
    private UdpClient udpClient;
    private IPEndPoint remoteEndPoint;

    public int power;
    public int cadence;

    private const int Port = 5005;

    void Start()
    {
        try
        {
            udpClient = new UdpClient(Port);
            remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

            udpClient.BeginReceive(ReceiveCallback, null);

            Debug.Log("ANT UDP Receiver started on port " + Port);
        }
        catch (System.Exception e)
        {
            Debug.LogError("ANT UDP Receiver error: " + e.Message);
        }
    }

    private void ReceiveCallback(System.IAsyncResult result)
    {
        try
        {
            byte[] data = udpClient.EndReceive(result, ref remoteEndPoint);
            string message = Encoding.UTF8.GetString(data);

            string[] values = message.Split(',');

            if (values.Length == 2 &&
                int.TryParse(values[0], out int receivedPower) &&
                int.TryParse(values[1], out int receivedCadence))
            {
                power = receivedPower;
                cadence = receivedCadence;
            }

            udpClient.BeginReceive(ReceiveCallback, null);
        }
        catch (System.ObjectDisposedException)
        {
            // Receiver was closed.
        }
        catch (System.Exception e)
        {
            Debug.LogError("ANT UDP receive error: " + e.Message);
        }
    }

    void OnApplicationQuit()
    {
        udpClient?.Close();
    }
}