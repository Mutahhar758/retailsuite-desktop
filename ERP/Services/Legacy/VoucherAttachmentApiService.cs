using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using ERP.Dtos.Authentication;
using Newtonsoft.Json;

namespace ERP.Services.Legacy
{
    internal class VoucherAttachmentApiService : ApiServiceBase
    {
        public async Task<PresignedUploadUrlDto> GetUploadUrlAsync(string endpointSegment, string fileName)
        {
            using (var client = CreateClient())
            {
                var url = "api/" + endpointSegment.Trim('/') + "/attachments/presigned-upload-url?fileName=" + Uri.EscapeDataString(fileName);
                var response = await client.PostAsync(url, null);
                await EnsureSuccessWithServerMessageAsync(response);
                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<PresignedUploadUrlDto>>(json);
                return payload != null ? payload.Body : null;
            }
        }

        public async Task<string> UploadDirectAsync(string endpointSegment, string filePath)
        {
            var fileName = Path.GetFileName(filePath);
            var presigned = await GetUploadUrlAsync(endpointSegment, fileName);
            if (presigned == null || string.IsNullOrWhiteSpace(presigned.UploadUrl) || string.IsNullOrWhiteSpace(presigned.FileId))
                throw new Exception("Server did not return a valid upload URL for the attachment.");

            await UploadFileAsync(presigned.UploadUrl, filePath);
            return presigned.FileId;
        }

        public async Task<List<VoucherAttachmentDto>> GetAttachmentsAsync(string endpointSegment, string voucherNo)
        {
            using (var client = CreateClient())
            {
                var url = "api/" + endpointSegment.Trim('/') + "/" + Uri.EscapeDataString(voucherNo) + "/attachments";
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);
                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<VoucherAttachmentDto>>>(json);
                return payload != null && payload.Body != null ? payload.Body : new List<VoucherAttachmentDto>();
            }
        }

        public async Task<VoucherAttachmentDto> AddAttachmentAsync(
            string endpointSegment,
            string voucherNo,
            string mediaId,
            string fileName,
            string description = null)
        {
            using (var client = CreateClient())
            {
                var body = new
                {
                    mediaId = mediaId,
                    fileName = fileName,
                    description = description ?? fileName
                };
                var content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
                var url = "api/" + endpointSegment.Trim('/') + "/" + Uri.EscapeDataString(voucherNo) + "/attachments";
                var response = await client.PostAsync(url, content);
                await EnsureSuccessWithServerMessageAsync(response);
                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<VoucherAttachmentDto>>(json);
                return payload != null ? payload.Body : null;
            }
        }

        public async Task DeleteAttachmentAsync(string endpointSegment, string voucherNo, int attachmentId)
        {
            using (var client = CreateClient())
            {
                var url = "api/" + endpointSegment.Trim('/') + "/" + Uri.EscapeDataString(voucherNo) + "/attachments/" + attachmentId;
                var response = await client.DeleteAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);
            }
        }
    }

    public class VoucherAttachmentDto
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("vType")]
        public string VType { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("mediaId")]
        public string MediaId { get; set; }

        [JsonProperty("fileName")]
        public string FileName { get; set; }

        [JsonProperty("fileUrl")]
        public string FileUrl { get; set; }

        [JsonProperty("downloadUrl")]
        public string DownloadUrl { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("createdOn")]
        public DateTime CreatedOn { get; set; }

        [JsonProperty("createdBy")]
        public string CreatedBy { get; set; }
    }
}
