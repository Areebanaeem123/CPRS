using DTO.JsonModel;
using DTO.Membership;
using DTO.Primitives;
using DTO.Qualification;
using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;
using System;
using System.Collections.Generic;
using System.Text;

namespace CPRS_Computing_Professional_Registration_System.Interfaces.Applications.ComputingGraduate
{
    public interface IQualificationBL
    {
        Task<bool> HasExistingCgApplicationAsync(string userId, CancellationToken cancellationToken);
        Task<string> GetCgApplicationCardStateAsync(string userId, CancellationToken cancellationToken);
        Task<StringReturnDTO> ApplyForCG(string UserId, AddGraduationInfoDTO model, CancellationToken cancellationToken);
        MatricInformationDTO GetMatricInfo(string userId);
        InterInformationDTO GetInterInfo(string userId);
        JsonReturnDTO SaveMatricInfo(string UserId, SaveMatricInfoDTO model);
        JsonReturnDTO SaveInterInfor(string UserId, SaveInterInfoDTO model);
        GraduationInformationDTO GetGraduateInfo(string userId);
        JsonReturnDTO SaveGraduateInfo(string userId, SaveGraduationInfoDTO model);
        CgApplicationProgressDTO GetCgApplicationProgress(string userId);
        EmploymentDTO GetCgEmploymentInformation(string userId);

        JsonReturnDTO SaveEmploymentInfo(string UserId, EmploymentDTO model);
        JsonReturnDTO SaveNewEmployment(string UserId, AddNewEmpDTO model);
    }
}
