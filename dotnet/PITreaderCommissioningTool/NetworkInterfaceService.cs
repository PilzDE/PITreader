// Copyright (c) 2023 Pilz GmbH & Co. KG
//
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"),
// to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
// and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice (including the next paragraph) shall be included in all copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
// WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.NetworkInformation;
using Makaretu.Dns;

namespace Pilz.PITreader.CommissioningTool
{
    internal class NetworkInterfaceService
    {
        public static IEnumerable<NetworkInterface> GetMatchingInterfaces(IPAddress targetAddress)
        {
            var nics = MulticastService.GetNetworkInterfaces();

            foreach (var nic in nics)
            {
                var properties = nic.GetIPProperties();
                if (properties.UnicastAddresses.Any(a => IsInSameSubnet(a.Address, a.PrefixLength, targetAddress)))
                {
                    yield return nic;
                }
            }
        }

        /// <summary>
        /// Checks if the target address is in the subnet defined by the interface address and prefix length.
        /// </summary>
        internal static bool IsInSameSubnet(IPAddress interfaceAddress, int prefixLength, IPAddress targetAddress)
        {
            if (interfaceAddress.AddressFamily != targetAddress.AddressFamily)
            {
                return false;
            }

            byte[] network = interfaceAddress.GetAddressBytes();
            byte[] target = targetAddress.GetAddressBytes();

            if (prefixLength < 0 || prefixLength > network.Length * 8)
            {
                return false;
            }

            int fullBytes = prefixLength / 8;
            for (int i = 0; i < fullBytes; i++)
            {
                if (network[i] != target[i])
                {
                    return false;
                }
            }

            int remainingBits = prefixLength % 8;
            if (remainingBits == 0)
            {
                return true;
            }

            int mask = 0xFF << (8 - remainingBits) & 0xFF;
            return (network[fullBytes] & mask) == (target[fullBytes] & mask);
        }
    }
}
