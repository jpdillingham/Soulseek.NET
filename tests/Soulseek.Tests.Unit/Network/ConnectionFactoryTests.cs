// <copyright file="ConnectionFactoryTests.cs" company="JP Dillingham">
//     Copyright (c) JP Dillingham. All rights reserved.
//
//     This program is free software: you can redistribute it and/or modify
//     it under the terms of the GNU General Public License as published by
//     the Free Software Foundation, either version 3 of the License, or
//     (at your option) any later version.
//
//     This program is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//     GNU General Public License for more details.
//
//     You should have received a copy of the GNU General Public License
//     along with this program.  If not, see https://www.gnu.org/licenses/.
// </copyright>

namespace Soulseek.Tests.Unit
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Net;
    using System.Net.Sockets;
    using AutoFixture.Xunit2;
    using Moq;
    using Soulseek.Network;
    using Soulseek.Network.Tcp;
    using Xunit;

#pragma warning disable IDE0039 // Use local function
    public class ConnectionFactoryTests
    {
        [Trait("Category", "GetTransferConnection")]
        [Theory(DisplayName = "GetTransferConnection returns the expected connection"), AutoData]
        internal void GetTransferConneciton_Returns_The_Expected_Connection(IPEndPoint endpoint)
        {
            var options = new ConnectionOptions();
            var c = new ConnectionFactory().GetTransferConnection(endpoint, options);

            Assert.Equal(endpoint.Address, c.IPEndPoint.Address);
            Assert.Equal(endpoint.Port, c.IPEndPoint.Port);

            Assert.Equal(options.ReadBufferSize, c.Options.ReadBufferSize);
            Assert.Equal(options.WriteBufferSize, c.Options.WriteBufferSize);
            Assert.Equal(options.ConnectTimeout, c.Options.ConnectTimeout);
            Assert.Equal(options.InactivityTimeout, c.Options.InactivityTimeout);
        }

        [Trait("Category", "GetTransferConnection")]
        [Theory(DisplayName = "GetTransferConnection uses default options if not specified"), AutoData]
        internal void GetTransferConneciton_Uses_Default_Options_If_Not_Specified(IPEndPoint endpoint)
        {
            var c = new ConnectionFactory().GetTransferConnection(endpoint);

            Assert.NotNull(c.Options);
        }

        [Trait("Category", "GetServerConnection")]
        [Theory(DisplayName = "GetServerConnection returns the expected connection"), AutoData]
        internal void GetServerConneciton_Returns_The_Expected_Connection(IPEndPoint endpoint)
        {
            var options = new ConnectionOptions();

            bool connect = false;
            EventHandler connected = (s, a) => { connect = true; };

            bool disconnect = false;
            EventHandler<ConnectionDisconnectedEventArgs> disconnected = (s, a) => { disconnect = true; };

            bool read = false;
            EventHandler<MessageEventArgs> messageRead = (s, a) => { read = true; };

            bool written = false;
            EventHandler<MessageEventArgs> messageWritten = (s, a) => { written = true; };

            var c = new ConnectionFactory().GetServerConnection(endpoint, connected, disconnected, messageRead, messageWritten, options);

            Assert.Equal(endpoint.Address, c.IPEndPoint.Address);
            Assert.Equal(endpoint.Port, c.IPEndPoint.Port);

            c.RaiseEvent(typeof(Connection), "Connected", EventArgs.Empty);
            Assert.True(connect);

            c.RaiseEvent(typeof(Connection), "Disconnected", new ConnectionDisconnectedEventArgs("foo"));
            Assert.True(disconnect);

            c.RaiseEvent("MessageRead", new MessageEventArgs(new byte[4]));
            Assert.True(read);

            c.RaiseEvent("MessageWritten", new MessageEventArgs(new byte[4]));
            Assert.True(written);

            Assert.Equal(options.ReadBufferSize, c.Options.ReadBufferSize);
            Assert.Equal(options.WriteBufferSize, c.Options.WriteBufferSize);
            Assert.Equal(options.ConnectTimeout, c.Options.ConnectTimeout);
            Assert.Equal(-1, c.Options.InactivityTimeout);
        }

        [Trait("Category", "GetServerConnection")]
        [Theory(DisplayName = "GetServerConnection uses default options if not specified"), AutoData]
        internal void GetServerConneciton_Uses_Default_Options_If_Not_Specified(IPEndPoint endpoint)
        {
            EventHandler connected = (s, a) => { };
            EventHandler<ConnectionDisconnectedEventArgs> disconnected = (s, a) => { };
            EventHandler<MessageEventArgs> messageRead = (s, a) => { };
            EventHandler<MessageEventArgs> messageWritten = (s, a) => { };

            var c = new ConnectionFactory().GetServerConnection(endpoint, connected, disconnected, messageRead, messageWritten);

            Assert.NotNull(c.Options);
        }

        [Trait("Category", "GetMessageConnection")]
        [Theory(DisplayName = "GetMessageConnection returns the expected connection"), AutoData]
        internal void GetMessageConnection_Returns_The_Expected_Connection(string username, IPEndPoint endpoint)
        {
            var options = new ConnectionOptions();

            var c = new ConnectionFactory().GetMessageConnection(username, endpoint, options);

            Assert.Equal(endpoint.Address, c.IPEndPoint.Address);
            Assert.Equal(endpoint.Port, c.IPEndPoint.Port);

            Assert.Equal(options.ReadBufferSize, c.Options.ReadBufferSize);
            Assert.Equal(options.WriteBufferSize, c.Options.WriteBufferSize);
            Assert.Equal(options.ConnectTimeout, c.Options.ConnectTimeout);
            Assert.Equal(options.InactivityTimeout, c.Options.InactivityTimeout);
        }

        [Trait("Category", "GetMessageConnection")]
        [Theory(DisplayName = "GetMessageConnection uses default options if not specified"), AutoData]
        internal void GetMessageConnection_Uses_Default_Options_If_Not_Specified(string username, IPEndPoint endpoint)
        {
            var c = new ConnectionFactory().GetMessageConnection(username, endpoint);

            Assert.NotNull(c.Options);
        }

        [Trait("Category", "GetDistributedConnection")]
        [Theory(DisplayName = "GetDistributedConnection returns the expected connection"), AutoData]
        internal void GetDistributedConnection_Returns_The_Expected_Connection(string username, IPEndPoint endpoint)
        {
            var options = new ConnectionOptions();

            var c = new ConnectionFactory().GetDistributedConnection(username, endpoint, options);

            Assert.Equal(endpoint.Address, c.IPEndPoint.Address);
            Assert.Equal(endpoint.Port, c.IPEndPoint.Port);

            Assert.Equal(options.ReadBufferSize, c.Options.ReadBufferSize);
            Assert.Equal(options.WriteBufferSize, c.Options.WriteBufferSize);
            Assert.Equal(options.ConnectTimeout, c.Options.ConnectTimeout);
            Assert.Equal(options.InactivityTimeout, c.Options.InactivityTimeout);

            Assert.Equal(1, c.CodeLength);
        }

        [Trait("Category", "GetDistributedConnection")]
        [Theory(DisplayName = "GetDistributedConnection uses default options if not specified"), AutoData]
        internal void GetDistributedConnection_Uses_Default_Options_If_Not_Specified(string username, IPEndPoint endpoint)
        {
            var c = new ConnectionFactory().GetDistributedConnection(username, endpoint);

            Assert.NotNull(c.Options);
        }

        [Trait("Category", "Dispose")]
        [Theory(DisplayName = "Dispose disposes remaining connections")]
        [InlineData("distributed")]
        [InlineData("message")]
        [InlineData("server")]
        [InlineData("transfer")]
        internal void Dispose_Disposes_Remaining_Connections(string type)
        {
            var tcpClient = GetTcpClientMock();
            var factory = new ConnectionFactory();
            var c = GetConnection(factory, type, tcpClient.Object);

            Assert.Same(c, Assert.Single(GetTrackedConnections(factory)).Key);
            tcpClient.Verify(m => m.Dispose(), Times.Never);

            factory.Dispose();

            Assert.Equal(ConnectionState.Disconnected, c.State);
            Assert.Empty(GetTrackedConnections(factory));
            tcpClient.Verify(m => m.Dispose(), Times.Once);
        }

        [Trait("Category", "Dispose")]
        [Theory(DisplayName = "Connections created after Dispose are disposed")]
        [InlineData("distributed")]
        [InlineData("message")]
        [InlineData("server")]
        [InlineData("transfer")]
        internal void Connections_Created_After_Dispose_Are_Disposed(string type)
        {
            var tcpClient = GetTcpClientMock();
            var factory = new ConnectionFactory();
            factory.Dispose();

            var c = GetConnection(factory, type, tcpClient.Object);

            Assert.Equal(ConnectionState.Disconnected, c.State);
            Assert.Empty(GetTrackedConnections(factory));
            tcpClient.Verify(m => m.Dispose(), Times.Once);
        }

        [Trait("Category", "Dispose")]
        [Fact(DisplayName = "Dispose disposes all connections if disposing them throws")]
        internal void Dispose_Disposes_All_Connections_If_Disposing_Them_Throws()
        {
            var factory = new ConnectionFactory();
            var connections = Enumerable.Range(0, 3)
                .Select(_ => GetConnection(factory, "message", GetTcpClientMock().Object))
                .ToList();

            // every connection throws, so that this doesn't depend on the order in which they are disposed
            connections.ForEach(c => c.Disconnected += (s, a) => throw new InvalidOperationException("foo"));

            var ex = Record.Exception(() => factory.Dispose());

            Assert.Null(ex);
            Assert.All(connections, c => Assert.Equal(ConnectionState.Disconnected, c.State));
        }

        [Trait("Category", "Dispose")]
        [Fact(DisplayName = "Dispose does not throw if called more than once")]
        internal void Dispose_Does_Not_Throw_If_Called_More_Than_Once()
        {
            var factory = new ConnectionFactory();
            GetConnection(factory, "message", GetTcpClientMock().Object);

            factory.Dispose();
            var ex = Record.Exception(() => factory.Dispose());

            Assert.Null(ex);
        }

        [Trait("Category", "Disconnected")]
        [Fact(DisplayName = "Disconnected connections are no longer tracked")]
        internal void Disconnected_Connections_Are_No_Longer_Tracked()
        {
            var factory = new ConnectionFactory();
            var c1 = GetConnection(factory, "message", GetTcpClientMock().Object);
            var c2 = GetConnection(factory, "message", GetTcpClientMock().Object);

            Assert.Equal(2, GetTrackedConnections(factory).Count);

            c1.Disconnect("foo");

            Assert.Same(c2, Assert.Single(GetTrackedConnections(factory)).Key);
            Assert.NotEqual(ConnectionState.Disconnected, c2.State);
        }

        private static ConcurrentDictionary<IConnection, byte> GetTrackedConnections(ConnectionFactory factory)
            => factory.GetProperty<ConcurrentDictionary<IConnection, byte>>("Connections");

        private static Mock<ITcpClient> GetTcpClientMock()
        {
            var mock = new Mock<ITcpClient>();
            mock.Setup(m => m.Client).Returns(new Socket(SocketType.Stream, ProtocolType.Tcp));

            return mock;
        }

        private static IConnection GetConnection(ConnectionFactory factory, string type, ITcpClient tcpClient)
        {
            var endpoint = new IPEndPoint(IPAddress.Loopback, 1);

            switch (type)
            {
                case "distributed":
                    return factory.GetDistributedConnection("username", endpoint, tcpClient: tcpClient);
                case "message":
                    return factory.GetMessageConnection("username", endpoint, tcpClient: tcpClient);
                case "server":
                    return factory.GetServerConnection(endpoint, (s, a) => { }, (s, a) => { }, (s, a) => { }, (s, a) => { }, tcpClient: tcpClient);
                case "transfer":
                    return factory.GetTransferConnection(endpoint, tcpClient: tcpClient);
                default:
                    throw new ArgumentException($"Unknown connection type {type}", nameof(type));
            }
        }
    }
#pragma warning restore IDE0039 // Use local function
}
