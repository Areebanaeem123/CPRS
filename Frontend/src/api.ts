export const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5185'

export type AuthUser = {
    name: string
    email: string
    phoneNumber: string
    message: string
}

export type AuthMessage = {
    message: string
}

export type RegisterPayload = {
    name: string
    fatherName: string
    mobileNumber: string
    email: string
    password: string
    confirmPassword: string
    isPakistani: boolean
    cnic: string | null
    passportNumber: string | null
    acceptedDisclaimer: boolean
}

export type BasicInfoPayload = {
    ApplicantName: string
    FatherName: string
    MotherName: string
    CNIC: string | null
    DOB: string
    Email: string
    NationalityID: string
    PhoneNumber: string
    PassportNumber: string | null
    IsPakistani: boolean | null
    ReligionID: number
    GenderID: number
}

export type BasicInfoReadModel = {
    applicantName: string | null
    fatherName: string | null
    motherName: string | null
    cnic: string | null
    passportNumber: string | null
    dob: string | null
    email: string | null
    nationalityID: string | null
    phoneNumber: string | null
    isPakistani: boolean | null
    religionID: number | null
    genderID: number | null
    applicantNameLocked: boolean
    cnicLocked: boolean
    passportNumberLocked: boolean
    emailLocked: boolean
    applicantTypeLocked: boolean
}

export type AddressLookupOption = { id: number; name: string }

export type CgAasLookups = {
    institutes: AddressLookupOption[]
    programCategories: AddressLookupOption[]
    batchYears: AddressLookupOption[]
    sessions: AddressLookupOption[]
}

export type CgEducationLookups = {
    boards: AddressLookupOption[]
    matricProgramCategories: AddressLookupOption[]
    intermediateProgramCategories: AddressLookupOption[]
}

export type MatricInformationReadModel = {
    boardNameID: number
    certificateID: number
    batchYearID: number
    passingYearID: number
    percentage: number
    totalmarks: number
    obtainedMarks: number
    marksheetFile: string | null
    certificateFile: string | null
    isDone: boolean
}

export type IntermediateInformationReadModel = MatricInformationReadModel

export type MatricInformationPayload = {
    BoardNameID: number
    CertificateID: number
    BatchYearID: number
    PassingYearID: number
    Percentage: number
    Totalmarks: number
    ObtainedMarks: number
    MarksheetFile: string | null
    MarksheetContentType: string | null
    CertificateFile: string | null
    CertificateContentType: string | null
}

export type IntermediateInformationPayload = MatricInformationPayload

export type CgGraduateInformationReadModel = {
    instituteID: number
    programCategoryID: number
    intakeBatchYearID: number
    intakeBatchSessionID: number
    completionYear: number
    degreeAwardingInstituteID: number | null
    isAffiliated: boolean
    isLocked: boolean
    isAccredited: boolean
    institute: string | null
    programCat: string | null
    degreeAwardingInstituteName: string | null
    intakeBatchYear: string | null
    intakeBatchSession: string | null
    passingYear: string | null
    obtainedCGPA: number
    totalCGPA: number
    isAttested: boolean
    ticketNumber: string | null
    transcript1: string | null
    transcript2: string | null
    degree: string | null
}

export type CgGraduateInformationPayload = {
    InstituteID: number
    ProgramCatID: number
    IntakeBatchYearID: number
    IntakeBatchSessionID: number
    PassingYearID: number
    ObtainedCGPA: number
    TotalCGPA: number
    IsAttested: boolean
    TicketNumber: string | null
    IsAffiliated: boolean
    DegreeAwardingInstituteID: number | null
    Transcript1: string | null
    Transcript1ContentType: string | null
    Transcript2: string | null
    Transcript2ContentType: string | null
    Degree: string | null
    DegreeContentType: string | null
}

export type ApplyForCGPayload = {
    InstituteID: number
    ProgramCategoryID: number
    IntakeBatchYear: number
    IntakeBatchSession: number
    CompletionYear: number
}

export type CgApplicationProgress = {
    steps: Record<string, boolean>
    missingSteps: string[]
    isAccredited: boolean | null
    isSubmitted: boolean
}

export type CgEmploymentCompany = AddressLookupOption

export type CgEmploymentInformationReadModel = {
    companyId: number
    companyName: string | null
    otherCompanyName: string | null
    fypProjectName: string | null
    employmentTypeId: number
    designation: string | null
    contactNo: string | null
    maxSalary: number
    minSalary: number
    joiningDate: string | null
    leavingDate: string | null
    experience: number
    isEmployed: boolean | null
    isDone: boolean
}

export type CgEmploymentInformationPayload = {
    CompanyId: number
    CompanyName: string | null
    OtherCompanyName: string | null
    FYPProjectName: string | null
    EmploymentTypeId: number
    Designation: string | null
    ContactNo: string | null
    MaxSalary: number
    MinSalary: number
    joiningDate: string | null
    leavingDate: string | null
    Experience: number
    IsEmployed: boolean
    IsDone: boolean
}

export type MailingInfoReadModel = {
    address: string | null
    cityID: number
    districtID: number
    provinceID: number
    countryID: number
    isLocked: boolean
}

export type MailingInfoPayload = {
    Address: string
    CityID: number
    DistrictID: number
    ProvinceID: number
    CountryID: number
    IsPakistani: boolean
}

type ProblemBody = {
    title?: string
    message?: string
    detail?: string
    code?: string
    errors?: Record<string, string[] | string>
}

export class ApiError extends Error {
    status: number
    code?: string

    constructor(message: string, status = 0, code?: string) {
        super(message)
        this.name = 'ApiError'
        this.status = status
        this.code = code
    }
}

function extractMessage(data: unknown): string | undefined {
    if (!data || typeof data !== 'object') return undefined
    const problem = data as ProblemBody
    if (problem.errors) {
        for (const value of Object.values(problem.errors)) {
            const message = Array.isArray(value) ? value[0] : value
            if (message) return message
        }
    }
    return problem.message || problem.detail || problem.title
}

async function request<T>(path: string, body?: unknown): Promise<T> {
    let response: Response
    try {
        const isFormData = typeof FormData !== 'undefined' && body instanceof FormData
        response = await fetch(`${API_BASE_URL}${path}`, {
            method: body === undefined ? 'GET' : 'POST',
            credentials: 'include',
            headers: body === undefined || isFormData ? undefined : { 'Content-Type': 'application/json' },
            body: body === undefined ? undefined : isFormData ? body : JSON.stringify(body),
        })
    } catch {
        throw new ApiError(`Unable to reach the server at ${API_BASE_URL}. Make sure the backend is running.`)
    }

    const text = await response.text()
    let data: unknown = null
    if (text) {
        try {
            data = JSON.parse(text)
        } catch {
            data = null
        }
    }

    if (!response.ok) {
        const message = extractMessage(data) ?? `Request failed with status ${response.status}.`
        const code = data && typeof data === 'object' ? (data as ProblemBody).code : undefined
        throw new ApiError(message, response.status, code)
    }

    return data as T
}

export const register = (payload: RegisterPayload) =>
    request<AuthMessage>('/api/auth/register', payload)

export const login = (email: string, password: string) =>
    request<AuthUser>('/api/auth/login', { email, password })

export const getBasicInformation = () =>
    request<BasicInfoReadModel>('/api/computing-graduate/basic-information')

export const getMailingInformation = () =>
    request<MailingInfoReadModel>('/api/computing-graduate/mailing-information')

export const getMailingProvinces = () =>
    request<AddressLookupOption[]>('/api/computing-graduate/lookups/provinces')

export const getCgAasLookups = () =>
    request<CgAasLookups>('/api/computing-graduate/lookups/aas')

export const getCgApplicationExists = () =>
    request<{ exists: boolean }>('/api/computing-graduate/application-exists')

export type CgApplicationCardState = 'notApplied' | 'started' | 'submitted' | 'rejected' | 'existing'

export const getCgApplicationCardState = () =>
    request<{ state: CgApplicationCardState }>('/api/computing-graduate/application-card-state')

export const applyForCG = (payload: ApplyForCGPayload) =>
    request<{ isError: boolean; message: string }>('/api/computing-graduate/apply', payload)

export const getCgEducationLookups = () =>
    request<CgEducationLookups>('/api/computing-graduate/lookups/education')

export const getMatricInformation = () =>
    request<MatricInformationReadModel>('/api/computing-graduate/matric-information')

export const saveMatricInformation = (payload: MatricInformationPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/matric-information', payload)

export const getIntermediateInformation = () =>
    request<IntermediateInformationReadModel>('/api/computing-graduate/intermediate-information')

export const saveIntermediateInformation = (payload: IntermediateInformationPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/intermediate-information', payload)

export const getCgGraduateInformation = () =>
    request<CgGraduateInformationReadModel>('/api/computing-graduate/graduate-information')

export const saveCgGraduateInformation = (payload: CgGraduateInformationPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/graduate-information', payload)

export const getCgApplicationProgress = () =>
    request<CgApplicationProgress>('/api/computing-graduate/application-progress')

export const getCgEmploymentCompanies = () =>
    request<CgEmploymentCompany[]>('/api/computing-graduate/lookups/companies')

export const getCgEmploymentInformation = () =>
    request<CgEmploymentInformationReadModel>('/api/computing-graduate/employment-information')

export const saveCgEmploymentInformation = (payload: CgEmploymentInformationPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/employment-information', payload)

export const getDegreeAwardingInstitutes = () =>
    request<AddressLookupOption[]>('/api/computing-graduate/lookups/degree-awarding-institutes')

export const getMailingDistricts = (provinceId: number) =>
    request<AddressLookupOption[]>(`/api/computing-graduate/lookups/provinces/${provinceId}/districts`)

export const getMailingCities = (provinceId: number) =>
    request<AddressLookupOption[]>(`/api/computing-graduate/lookups/provinces/${provinceId}/cities`)

export const saveMailingInformation = (payload: MailingInfoPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/mailing-information', payload)

export type DomicileInfoReadModel = {
    permanentAddress: string | null
    cityID: number
    districtID: number
    domicileProvinceID: number
    countryID: number
    isLocked: boolean
}

export type DomicileInfoPayload = {
    PermanentAddress: string
    CityID: number
    DistrictID: number
    DomicileProvinceID: number
    CountryID: number
    IsPakistani: boolean
}

export type IdentityDocumentsReadModel = {
    profilePhoto: string | null
    cnicFrontSide: string | null
    cnicBackSide: string | null
    isDone: boolean
}

export type IdentityDocumentsPayload = {
    applicantPhoto: string | null
    applicantPhotoContentType: string | null
    cnicFront: string | null
    cnicFrontContentType: string | null
    cnicBack: string | null
    cnicBackContentType: string | null
}

export const getDomicileInformation = () =>
    request<DomicileInfoReadModel>('/api/computing-graduate/domicile-address')

export const saveDomicileInformation = (payload: DomicileInfoPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/domicile-address', payload)

export const getIdentityDocuments = () =>
    request<IdentityDocumentsReadModel>('/api/computing-graduate/identity-documents')

export const saveIdentityDocuments = (payload: IdentityDocumentsPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/identity-documents', payload)

export const saveBasicInformation = (payload: BasicInfoPayload) =>
    request<{ icon: string; message: string; title: string }>('/api/computing-graduate/basic-information', payload)

export const resendVerification = (email: string) =>
    request<AuthMessage>('/api/auth/resend-verification', { email })

export const forgotPassword = (email: string) =>
    request<AuthMessage>('/api/auth/forgot-password', { email })

export const resetPassword = (payload: { email: string; password: string; confirmPassword: string; code: string }) =>
    request<AuthMessage>('/api/auth/reset-password', payload)

export const getCurrentUser = async (): Promise<AuthUser | null> => {
    let response: Response
    try {
        response = await fetch(`${API_BASE_URL}/api/auth/me`, { credentials: 'include' })
    } catch {
        throw new ApiError(`Unable to reach the server at ${API_BASE_URL}. Make sure the backend is running.`)
    }

    if (response.status === 401) return null
    if (response.status === 204) return null

    const text = await response.text()
    let data: unknown = null
    if (text) {
        try {
            data = JSON.parse(text)
        } catch {
            data = null
        }
    }

    if (!response.ok) {
        throw new ApiError(extractMessage(data) ?? `Request failed with status ${response.status}.`, response.status)
    }

    return data as AuthUser
}

export const logout = () => request<void>('/api/auth/logout', {})

export type ReviewApplicationData = {
    applicantName: string | null
    fatherName: string | null
    motherName: string | null
    cnic: string | null
    dob: string | null
    email: string | null
    nationality: string | null
    phoneNumber: string | null
    religion: string | null
    gender: string | null
    address: string | null
    city: string | null
    district: string | null
    province: string | null
    country: string | null
    isPakistani: boolean
    permanentAddress: string | null
    domicileCity: string | null
    domicileDistrict: string | null
    domicileProvince: string | null
    domicileCountry: string | null
    profilePhoto: string | null
    cnicFrontSide: string | null
    cnicBackSide: string | null
    matricBoardName: string | null
    matricCertificate: string | null
    matricBatchYear: string | null
    matricPassingYear: string | null
    matricPercentage: string | null
    matricTotalmarks: string | null
    matricObtainedMarks: string | null
    matricMarksheetDocument: string | null
    matricCertificateDocument: string | null
    interBoardName: string | null
    interCertificate: string | null
    interBatchYear: string | null
    interPassingYear: string | null
    interPercentage: string | null
    interMarksheet: string | null
    intermediateCertificate: string | null
    interTotalmarks: string | null
    interObtainedMarks: string | null
    institute: string | null
    programCat: string | null
    instituteType: string | null
    degreeAwardingInstituteName: string | null
    intakeBatchYear: string | null
    intakeBatchSession: string | null
    passingYear: string | null
    cgpa: string | null
    totalCGPA: string | null
    transcript1: string | null
    transcript2Optional: string | null
    degree: string | null
    isAttested: boolean
    isTicketNumberRequired: boolean
    ticketNumber: string | null
    isAccredited: boolean | null
    companyId: number
    companyName: string | null
    fypProjectName: string | null
    otherCompanyName: string | null
    employmentTypeId: number
    employmentType: string | null
    designation: string | null
    contactNo: string | null
    maxSalary: number
    minSalary: number
    joiningDate: string | null
    leavingDate: string | null
    experience: number | null
    isEmployed: boolean
}

export const getReviewApplication = () =>
    request<ReviewApplicationData>('/api/computing-graduate/review-application')

export type CgOverviewTimeline = {
    applicationStatus: number | null
    verificationStatus: number | null
    verificationComment: string | null
}

export const getCgOverviewTimeline = () =>
    request<CgOverviewTimeline | null>('/api/computing-graduate/application-timeline')

export type CgFeeChallan = {
    applicationId: number
    submittedOn: string | null
    bankDetailId: number | null
    amount: number | null
    amountInWords: string | null
    bankName: string | null
    bankBranch: string | null
    bankAccountNumber: string | null
    paymentType: string | null
    applicantName: string | null
    applicantIdentity: string | null
    membershipType: string | null
    duration: string | null
    selectedBankTypeId: number | null
    bankAddress: string | null
    depositDate: string | null
    depositAmount: number | null
    canUploadPaidChallan: boolean
    feeVerificationStatus: number | null
    feeVerificationComment: string | null
}

export const getCgFeeChallan = () =>
    request<CgFeeChallan>('/api/computing-graduate/fee-challan')

export type CgPaidChallanBankOption = { id: number; name: string }

export const getCgPaidChallanBankOptions = () =>
    request<CgPaidChallanBankOption[]>('/api/computing-graduate/fee-challan/banks')

export const submitCgPaidChallan = (
    file: File,
    bankTypeId: number,
    depositDate: string,
    depositAmount: number,
    bankAddress: string,
) => {
    const form = new FormData()
    form.append('paidChallan', file)
    form.append('bankTypeId', String(bankTypeId))
    form.append('depositDate', depositDate)
    form.append('depositAmount', String(depositAmount))
    form.append('bankAddress', bankAddress)
    return request<{ title: string; icon: string; message: string }>('/api/computing-graduate/fee-challan/paid-copy', form)
}

export type SubmitApplicationPayload = {
    membershipTypeId: number
    continueWithCg?: boolean
}

export const submitCgApplication = (payload: SubmitApplicationPayload) =>
    request<{ title: string; icon: string; message: string; isCpEligible?: boolean }>('/api/computing-graduate/submit-application', payload)
