using DTO.Basic_Information;
using DTO.DocumentUpload;
using DTO.JsonModel;
using DTO.Membership;
using DTO.UserStatistics;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Interfaces.Basic_Information
{
    public interface IBasicInfoBL
    {
        Task<BasicInfoReadDTO> GetBasicInfoAsync(string userId, CancellationToken cancellationToken);
        Task<(int StatusCode, JsonReturnDTO Response)> SaveBasicInfoAsync(string userId, BasicInfoDTO model, CancellationToken cancellationToken);
        Task<MailingInfoReadDTO> GetMailingInfoAsync(string userId, CancellationToken cancellationToken);
        Task<(int StatusCode, JsonReturnDTO Response)> SaveMailingInfoAsync(string userId, MailingInfoDTO model, CancellationToken cancellationToken);
        Task<DomicileInfoReadDTO> GetDomicileAddressAsync(string userId, CancellationToken cancellationToken);
        Task<(int StatusCode, JsonReturnDTO Response)> SaveDomicileInfoAsync(string userId, DomicileInfoDTO model, CancellationToken cancellationToken);
        DocUploadDTO GetUploadDocument(string userId);
        JsonReturnDTO SaveUploadDocument(string userId, DocumentUploadDTO model);

        UserStatisticsDTO UserInfoStatistics(string UserId, UserStatisticsDTO model);
    }
}