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

using System.CommandLine;
using Pilz.PITreader.Client;
using Pilz.PITreader.Client.Model;

namespace Pilz.PITreader.CommissioningTool.Tasks
{
    internal class OpcUaServerCertificateTask : ICommissioningTask
    {
        private Option<FileInfo> opcUaServerCertificateDestinationOption = new Option<FileInfo>(new[] { "--opc-ua-server-certificate-destination" }, "Path to which the OPC UA server certificate should be exported")
        {
            ArgumentHelpName = "path to file"
        };

        private Option<FileInfo> opcUaServerCertificateOption = new Option<FileInfo>(new[] { "--opc-ua-server-certificate" }, "Path to an externally generated OPC UA server certificate file (PEM incl. private key) to be uploaded to the device. Requires --commissioning-user.")
        {
            ArgumentHelpName = "path to file"
        };

        // Maximum file size accepted by the device
        private const long MaxCertificateFileSize = 5 * 1024;

        public OpcUaServerCertificateTask()
        {
            this.opcUaServerCertificateOption.ExistingOnly();
        }

        public Option[] Options => new Option[] { opcUaServerCertificateOption, opcUaServerCertificateDestinationOption };

        public bool CheckOptions(TaskContext context)
        {
            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            FileInfo? opcUaServerCertificate = context.GetValue(this.opcUaServerCertificateOption);
            if (opcUaServerCertificate != null)
            {
                if (opcUaServerCertificate.Length > MaxCertificateFileSize)
                {
                    context.LogError("OPC UA server certificate file exceeds the maximum size of 5 KB.");
                    return false;
                }

                string content = File.ReadAllText(opcUaServerCertificate.FullName);
                if (!content.Contains("-----BEGIN CERTIFICATE-----", StringComparison.Ordinal)
                    || !content.Contains("PRIVATE KEY-----", StringComparison.Ordinal))
                {
                    context.LogError("OPC UA server certificate file must be PEM encoded and contain the certificate as well as the private key.");
                    return false;
                }

                if (content.Contains("-----BEGIN ENCRYPTED PRIVATE KEY-----", StringComparison.Ordinal))
                {
                    context.LogError("The private key in the OPC UA server certificate file must not be encrypted.");
                    return false;
                }
            }

            FileInfo? opcUaServerCertificateDestination = context.GetValue(this.opcUaServerCertificateDestinationOption);
            if (opcUaServerCertificateDestination != null
                && (opcUaServerCertificateDestination.Directory?.Exists != true))
            {
                context.LogError("Directory to OPC UA server certificate destination does not exist.");
                return false;
            }

            return true;
        }

        public async Task RunAsync(TaskContext context)
        {
            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            FileInfo? opcUaServerCertificate = context.GetValue(opcUaServerCertificateOption);
            if (opcUaServerCertificate != null)
            {
                context.LogInfo("Uploading OPC UA server certificate to device...");
                ApiResponse<GenericResponse> uploadResponse;
                using (var fs = opcUaServerCertificate.OpenRead())
                {
                    uploadResponse = await (await context.GetClientAsync()).UploadOpcUaServerCertificate(fs);
                }

                if (!uploadResponse.Success)
                {
                    context.LogError("Unable to upload OPC UA server certificate: " + uploadResponse.ResponseCode);
                    context.Invocation.ExitCode = 1;
                    return;
                }
            }

            FileInfo? opcUaServerCertificateDestination = context.GetValue(opcUaServerCertificateDestinationOption);
            if (opcUaServerCertificateDestination != null)
            {
                context.LogInfo("Copying OPC UA server certificate to file system...");
                using (var fs = opcUaServerCertificateDestination.Open(FileMode.Create, FileAccess.Write))
                {
                    var response = await (await context.GetClientAsync()).GetOpcUaServerCertificate(fs);
                    if (!response.Success)
                    {
                        context.LogError("Unable to download OPC UA server certificate: " + response.ResponseCode);
                        context.Invocation.ExitCode = 2;
                    }
                }
            }
        }
    }
}
