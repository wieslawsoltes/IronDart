// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Net;
using System.Net.Sockets;
using System.Text;

namespace IronDart.Runtime.IO;

/// <summary>
/// Native bridges for dart:io socket operations.
/// Provides TCP/UDP socket support for network I/O.
/// </summary>
public static class SocketBridge
{
    #region TCP Client

    /// <summary>
    /// Connects to a TCP server.
    /// </summary>
    public static DartSocket Connect(string host, int port, bool? sourceAddressIPv6 = null, int? sourcePort = null)
    {
        var client = new TcpClient();
        
        if (sourcePort.HasValue)
        {
            var family = sourceAddressIPv6 == true ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork;
            var localEndPoint = new IPEndPoint(family == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, sourcePort.Value);
            client.Client.Bind(localEndPoint);
        }
        
        client.Connect(host, port);
        return new DartSocket(client.Client, host, port);
    }

    /// <summary>
    /// Connects to a TCP server asynchronously.
    /// </summary>
    public static async Task<DartSocket> ConnectAsync(string host, int port, bool? sourceAddressIPv6 = null, int? sourcePort = null)
    {
        var client = new TcpClient();
        
        if (sourcePort.HasValue)
        {
            var family = sourceAddressIPv6 == true ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork;
            var localEndPoint = new IPEndPoint(family == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, sourcePort.Value);
            client.Client.Bind(localEndPoint);
        }
        
        await client.ConnectAsync(host, port);
        return new DartSocket(client.Client, host, port);
    }

    #endregion

    #region TCP Server

    /// <summary>
    /// Creates a TCP server socket.
    /// </summary>
    public static DartServerSocket Bind(object address, int port, int backlog = 511, bool v6Only = false, bool shared = false)
    {
        var ipAddress = ResolveAddress(address);
        var listener = new TcpListener(ipAddress, port);
        
        if (shared)
        {
            listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        }
        
        listener.Start(backlog);
        return new DartServerSocket(listener);
    }

    /// <summary>
    /// Creates a TCP server socket asynchronously.
    /// </summary>
    public static Task<DartServerSocket> BindAsync(object address, int port, int backlog = 511, bool v6Only = false, bool shared = false)
    {
        return Task.FromResult(Bind(address, port, backlog, v6Only, shared));
    }

    #endregion

    #region UDP

    /// <summary>
    /// Creates a UDP socket bound to the specified address and port.
    /// </summary>
    public static DartRawDatagramSocket BindDatagram(object address, int port, bool reuseAddress = true, bool reusePort = false)
    {
        var ipAddress = ResolveAddress(address);
        var socket = new Socket(ipAddress.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        
        if (reuseAddress)
        {
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        }
        
        socket.Bind(new IPEndPoint(ipAddress, port));
        return new DartRawDatagramSocket(socket);
    }

    /// <summary>
    /// Creates a UDP socket asynchronously.
    /// </summary>
    public static Task<DartRawDatagramSocket> BindDatagramAsync(object address, int port, bool reuseAddress = true, bool reusePort = false)
    {
        return Task.FromResult(BindDatagram(address, port, reuseAddress, reusePort));
    }

    #endregion

    #region DNS

    /// <summary>
    /// Looks up IP addresses for a hostname.
    /// </summary>
    public static IList<string> Lookup(string host)
    {
        var addresses = Dns.GetHostAddresses(host);
        return addresses.Select(a => a.ToString()).ToList();
    }

    /// <summary>
    /// Looks up IP addresses for a hostname asynchronously.
    /// </summary>
    public static async Task<IList<string>> LookupAsync(string host)
    {
        var addresses = await Dns.GetHostAddressesAsync(host);
        return addresses.Select(a => a.ToString()).ToList();
    }

    /// <summary>
    /// Reverse DNS lookup.
    /// </summary>
    public static string? ReverseLookup(string address)
    {
        try
        {
            var ip = IPAddress.Parse(address);
            var entry = Dns.GetHostEntry(ip);
            return entry.HostName;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Reverse DNS lookup asynchronously.
    /// </summary>
    public static async Task<string?> ReverseLookupAsync(string address)
    {
        try
        {
            var ip = IPAddress.Parse(address);
            var entry = await Dns.GetHostEntryAsync(ip);
            return entry.HostName;
        }
        catch
        {
            return null;
        }
    }

    #endregion

    #region Network Interfaces

    /// <summary>
    /// Lists all network interfaces.
    /// </summary>
    public static IList<NetworkInterfaceInfo> ListInterfaces()
    {
        var result = new List<NetworkInterfaceInfo>();
        
        foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
        {
            var props = ni.GetIPProperties();
            foreach (var addr in props.UnicastAddresses)
            {
                result.Add(new NetworkInterfaceInfo
                {
                    Index = ni.GetIPProperties().GetIPv4Properties()?.Index ?? 0,
                    Name = ni.Name,
                    Address = addr.Address.ToString(),
                    IsIPv6 = addr.Address.AddressFamily == AddressFamily.InterNetworkV6
                });
            }
        }
        
        return result;
    }

    #endregion

    #region Helpers

    private static IPAddress ResolveAddress(object address)
    {
        return address switch
        {
            IPAddress ip => ip,
            string s when s == "any" || s == "0.0.0.0" => IPAddress.Any,
            string s when s == "anyIPv6" || s == "::" => IPAddress.IPv6Any,
            string s when s == "loopback" || s == "127.0.0.1" => IPAddress.Loopback,
            string s when s == "loopbackIPv6" || s == "::1" => IPAddress.IPv6Loopback,
            string s => IPAddress.Parse(s),
            _ => throw new ArgumentException($"Invalid address: {address}", nameof(address))
        };
    }

    #endregion
}

/// <summary>
/// Network interface information.
/// </summary>
public struct NetworkInterfaceInfo
{
    public int Index { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public bool IsIPv6 { get; set; }
}

/// <summary>
/// TCP client socket wrapper.
/// </summary>
public sealed class DartSocket : IDisposable
{
    private readonly Socket _socket;
    private readonly NetworkStream _stream;
    private bool _disposed;

    public DartSocket(Socket socket, string host, int port)
    {
        _socket = socket;
        _stream = new NetworkStream(socket, ownsSocket: false);
        RemoteHost = host;
        RemotePort = port;
    }

    public string RemoteHost { get; }
    public int RemotePort { get; }

    public string? LocalAddress => (_socket.LocalEndPoint as IPEndPoint)?.Address.ToString();
    public int LocalPort => (_socket.LocalEndPoint as IPEndPoint)?.Port ?? 0;

    public string? RemoteAddress => (_socket.RemoteEndPoint as IPEndPoint)?.Address.ToString();

    /// <summary>
    /// Reads data from the socket.
    /// </summary>
    public byte[] Read(int length)
    {
        var buffer = new byte[length];
        var bytesRead = _stream.Read(buffer, 0, length);
        if (bytesRead < length)
        {
            Array.Resize(ref buffer, bytesRead);
        }
        return buffer;
    }

    /// <summary>
    /// Reads data from the socket asynchronously.
    /// </summary>
    public async Task<byte[]> ReadAsync(int length)
    {
        var buffer = new byte[length];
        var bytesRead = await _stream.ReadAsync(buffer.AsMemory(0, length));
        if (bytesRead < length)
        {
            Array.Resize(ref buffer, bytesRead);
        }
        return buffer;
    }

    /// <summary>
    /// Reads a line from the socket.
    /// </summary>
    public string? ReadLine(Encoding? encoding = null)
    {
        encoding ??= Encoding.UTF8;
        var bytes = new List<byte>();
        int b;
        while ((b = _stream.ReadByte()) != -1)
        {
            if (b == '\n')
            {
                break;
            }
            if (b != '\r')
            {
                bytes.Add((byte)b);
            }
        }
        return bytes.Count > 0 ? encoding.GetString(bytes.ToArray()) : null;
    }

    /// <summary>
    /// Writes data to the socket.
    /// </summary>
    public void Write(byte[] data)
    {
        _stream.Write(data, 0, data.Length);
    }

    /// <summary>
    /// Writes data to the socket asynchronously.
    /// </summary>
    public async Task WriteAsync(byte[] data)
    {
        await _stream.WriteAsync(data);
    }

    /// <summary>
    /// Writes a string to the socket.
    /// </summary>
    public void WriteString(string text, Encoding? encoding = null)
    {
        encoding ??= Encoding.UTF8;
        var bytes = encoding.GetBytes(text);
        Write(bytes);
    }

    /// <summary>
    /// Flushes the socket.
    /// </summary>
    public void Flush() => _stream.Flush();

    /// <summary>
    /// Flushes the socket asynchronously.
    /// </summary>
    public Task FlushAsync() => _stream.FlushAsync();

    /// <summary>
    /// Closes the socket.
    /// </summary>
    public void Close()
    {
        _stream.Close();
        _socket.Close();
    }

    /// <summary>
    /// Gets or sets the read timeout in milliseconds.
    /// </summary>
    public int ReadTimeout
    {
        get => _socket.ReceiveTimeout;
        set => _socket.ReceiveTimeout = value;
    }

    /// <summary>
    /// Gets or sets the write timeout in milliseconds.
    /// </summary>
    public int WriteTimeout
    {
        get => _socket.SendTimeout;
        set => _socket.SendTimeout = value;
    }

    /// <summary>
    /// Gets or sets whether Nagle's algorithm is disabled.
    /// </summary>
    public bool NoDelay
    {
        get => _socket.NoDelay;
        set => _socket.NoDelay = value;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _stream.Dispose();
            _socket.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// TCP server socket wrapper.
/// </summary>
public sealed class DartServerSocket : IDisposable
{
    private readonly TcpListener _listener;
    private bool _disposed;

    public DartServerSocket(TcpListener listener)
    {
        _listener = listener;
    }

    public string? Address => (_listener.LocalEndpoint as IPEndPoint)?.Address.ToString();
    public int Port => (_listener.LocalEndpoint as IPEndPoint)?.Port ?? 0;

    /// <summary>
    /// Accepts an incoming connection.
    /// </summary>
    public DartSocket Accept()
    {
        var socket = _listener.AcceptSocket();
        var ep = socket.RemoteEndPoint as IPEndPoint;
        return new DartSocket(socket, ep?.Address.ToString() ?? "", ep?.Port ?? 0);
    }

    /// <summary>
    /// Accepts an incoming connection asynchronously.
    /// </summary>
    public async Task<DartSocket> AcceptAsync()
    {
        var socket = await _listener.AcceptSocketAsync();
        var ep = socket.RemoteEndPoint as IPEndPoint;
        return new DartSocket(socket, ep?.Address.ToString() ?? "", ep?.Port ?? 0);
    }

    /// <summary>
    /// Stops listening and closes the socket.
    /// </summary>
    public void Close()
    {
        _listener.Stop();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _listener.Stop();
            _disposed = true;
        }
    }
}

/// <summary>
/// UDP socket wrapper.
/// </summary>
public sealed class DartRawDatagramSocket : IDisposable
{
    private readonly Socket _socket;
    private bool _disposed;

    public DartRawDatagramSocket(Socket socket)
    {
        _socket = socket;
    }

    public string? Address => (_socket.LocalEndPoint as IPEndPoint)?.Address.ToString();
    public int Port => (_socket.LocalEndPoint as IPEndPoint)?.Port ?? 0;

    /// <summary>
    /// Receives a datagram.
    /// </summary>
    public Datagram Receive()
    {
        var buffer = new byte[65536];
        EndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
        var length = _socket.ReceiveFrom(buffer, ref remoteEP);
        var ep = remoteEP as IPEndPoint;
        var data = new byte[length];
        Array.Copy(buffer, data, length);
        return new Datagram(data, ep?.Address.ToString() ?? "", ep?.Port ?? 0);
    }

    /// <summary>
    /// Receives a datagram asynchronously.
    /// </summary>
    public async Task<Datagram> ReceiveAsync()
    {
        var buffer = new byte[65536];
        var result = await _socket.ReceiveFromAsync(buffer, SocketFlags.None, new IPEndPoint(IPAddress.Any, 0));
        var ep = result.RemoteEndPoint as IPEndPoint;
        var data = new byte[result.ReceivedBytes];
        Array.Copy(buffer, data, result.ReceivedBytes);
        return new Datagram(data, ep?.Address.ToString() ?? "", ep?.Port ?? 0);
    }

    /// <summary>
    /// Sends a datagram.
    /// </summary>
    public int Send(byte[] data, string address, int port)
    {
        var ep = new IPEndPoint(IPAddress.Parse(address), port);
        return _socket.SendTo(data, ep);
    }

    /// <summary>
    /// Sends a datagram asynchronously.
    /// </summary>
    public async Task<int> SendAsync(byte[] data, string address, int port)
    {
        var ep = new IPEndPoint(IPAddress.Parse(address), port);
        return await _socket.SendToAsync(data, SocketFlags.None, ep);
    }

    /// <summary>
    /// Joins a multicast group.
    /// </summary>
    public void JoinMulticast(string group, int? interfaceIndex = null)
    {
        var groupAddress = IPAddress.Parse(group);
        if (groupAddress.AddressFamily == AddressFamily.InterNetworkV6)
        {
            _socket.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.AddMembership, 
                new IPv6MulticastOption(groupAddress, interfaceIndex ?? 0));
        }
        else
        {
            _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, 
                new MulticastOption(groupAddress));
        }
    }

    /// <summary>
    /// Leaves a multicast group.
    /// </summary>
    public void LeaveMulticast(string group, int? interfaceIndex = null)
    {
        var groupAddress = IPAddress.Parse(group);
        if (groupAddress.AddressFamily == AddressFamily.InterNetworkV6)
        {
            _socket.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.DropMembership, 
                new IPv6MulticastOption(groupAddress, interfaceIndex ?? 0));
        }
        else
        {
            _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.DropMembership, 
                new MulticastOption(groupAddress));
        }
    }

    /// <summary>
    /// Closes the socket.
    /// </summary>
    public void Close() => _socket.Close();

    /// <summary>
    /// Gets or sets whether broadcast is enabled.
    /// </summary>
    public bool BroadcastEnabled
    {
        get => _socket.EnableBroadcast;
        set => _socket.EnableBroadcast = value;
    }

    /// <summary>
    /// Gets or sets the multicast TTL.
    /// </summary>
    public int MulticastHops
    {
        get => (int)(_socket.GetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive) ?? 1);
        set => _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, value);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _socket.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// Represents a received datagram.
/// </summary>
public readonly struct Datagram
{
    public byte[] Data { get; }
    public string Address { get; }
    public int Port { get; }

    public Datagram(byte[] data, string address, int port)
    {
        Data = data;
        Address = address;
        Port = port;
    }
}
