import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ArrowLeft, ArrowRight, Check, FileUp, PencilLine, ShieldCheck } from 'lucide-react'
import {
    getCgApplicationProgress,
    getCgEducationLookups,
    getCgEmploymentCompanies,
    getCgEmploymentInformation,
    getCgGraduateInformation,
    getDegreeAwardingInstitutes,
    getDomicileInformation,
    getIdentityDocuments,
    getIntermediateInformation,
    getMailingCities,
    getMailingDistricts,
    getMailingInformation,
    getMailingProvinces,
    getMatricInformation,
    saveCgEmploymentInformation,
    saveCgGraduateInformation,
    saveDomicileInformation,
    saveIdentityDocuments,
    saveIntermediateInformation,
    saveMatricInformation,
    getReviewApplication,
    submitCgApplication,
    type ReviewApplicationData,
} from './api'
import { SubmissionTypeDialog } from './SubmissionTypeDialog'
import { CpEligibilityDialog } from './CpEligibilityDialog'

export type Draft = Record<string, string>

type AddressOption = { id: number; name: string }
type MailingInfoLoad = {
    draft: Draft
    provinces: AddressOption[]
    districts: AddressOption[]
    cities: AddressOption[]
}
type MailingLocationOptions = { districts: AddressOption[]; cities: AddressOption[] }

type FieldDef = {
    key: string
    label: string
    type?: 'text' | 'date' | 'number' | 'email' | 'tel' | 'select' | 'file' | 'textarea'
    options?: string[]
    placeholder?: string
    optional?: boolean
    wide?: boolean
    readOnly?: boolean
    min?: number
    when?: (draft: Draft) => boolean
    compute?: (draft: Draft) => string
    step?: string
}

type SubStep = { id: string; group: string; title: string; description: string; fields: FieldDef[] }

const associateExperienceMinimumYears = 2

const percentage = (obtainedKey: string, totalKey: string) => (draft: Draft) => {
    const obtained = Number(draft[obtainedKey])
    const total = Number(draft[totalKey])
    if (!draft[obtainedKey] || !total || obtained < 0 || obtained > total) return ''
    return `${((obtained / total) * 100).toFixed(2)}%`
}

const addressFields = (prefix: string): FieldDef[] => [
    { key: `${prefix}Province`, label: 'Domicile Province', type: 'select' },
    { key: `${prefix}District`, label: 'Domicile District', type: 'select' },
    { key: `${prefix}City`, label: 'Domicile City', type: 'select' },
    { key: `${prefix}Address`, label: 'Domicile Address', type: 'textarea', placeholder: 'House no., street, area, sector', wide: true },
]

const mailingFields: FieldDef[] = [
    { key: 'mailingProvince', label: 'Province', type: 'select' },
    { key: 'mailingDistrict', label: 'District', type: 'select' },
    { key: 'mailingCity', label: 'City', type: 'select' },
    { key: 'mailingAddress', label: 'Complete address', type: 'textarea', placeholder: 'House no., street, area, sector', wide: true },
]

const subSteps: SubStep[] = [
    {
        id: 'personal', group: 'Personal info', title: 'Personal details', description: 'Your details must match your CNIC or passport.',
        fields: [
            { key: 'fullName', label: 'Full name' },
            { key: 'fatherName', label: "Father's name" },
            { key: 'motherName', label: "Mother's name" },
            { key: 'maritalStatus', label: 'Marital status', type: 'select', options: ['Single', 'Married', 'Divorced', 'Widowed'] },
            { key: 'spouseName', label: "Spouse's name", when: (draft) => draft.maritalStatus === 'Married' },
            { key: 'applicantType', label: 'Applicant type', type: 'select', options: ['Pakistani', 'Foreigner'] },
            { key: 'cnic', label: 'CNIC', placeholder: '00000-0000000-0', when: (draft) => draft.applicantType === 'Pakistani' },
            { key: 'passport', label: 'Passport number', when: (draft) => draft.applicantType === 'Foreigner' },
            { key: 'phone', label: 'Phone number', type: 'tel', placeholder: '+92 300 0000000' },
            { key: 'dob', label: 'Date of birth', type: 'date' },
            { key: 'nationality', label: 'Nationality', placeholder: 'Pakistani' },
            { key: 'email', label: 'Email address', type: 'email' },
            { key: 'gender', label: 'Gender', type: 'select', options: ['Male', 'Female', 'Transgender'] },
            { key: 'religion', label: 'Religion', type: 'select', options: ['Islam', 'Hinduism', 'Christianity', 'Other'] },
        ],
    },
    { id: 'mailing', group: 'Personal info', title: 'Mailing address', description: 'Where your membership card and correspondence will be sent.', fields: mailingFields },
    { id: 'permanent', group: 'Personal info', title: 'Domicile Address', description: 'Your domicile address.', fields: addressFields('permanent') },
    {
        id: 'documents', group: 'Personal info', title: 'Identity documents', description: 'Upload JPG or PNG images, up to 500 KB each.',
        fields: [
            { key: 'docPhoto', label: 'Profile photo', type: 'file' },
            { key: 'docCnicFront', label: 'CNIC — front', type: 'file' },
            { key: 'docCnicBack', label: 'CNIC — back', type: 'file' },
            { key: 'docDomicile', label: 'Domicile certificate', type: 'file', optional: true },
        ],
    },
    {
        id: 'matric', group: 'Education', title: 'Matric / O-Level', description: 'Secondary school qualification.',
        fields: [
            { key: 'matricCertification', label: 'Certification', type: 'select' },
            { key: 'matricBoard', label: 'Board', type: 'select' },
            { key: 'matricBatchYear', label: 'Batch year', type: 'number', placeholder: 'YYYY' },
            { key: 'matricYear', label: 'Passing year', type: 'number', placeholder: 'YYYY' },
            { key: 'matricObtained', label: 'Obtained marks', type: 'number' },
            { key: 'matricTotal', label: 'Total marks', type: 'number' },
            { key: 'matricPercentage', label: 'Percentage', compute: percentage('matricObtained', 'matricTotal') },
            { key: 'matricMarksheet', label: 'Marksheet', type: 'file' },
            { key: 'matricCertificate', label: 'Certificate', type: 'file', wide: true },
        ],
    },
    {
        id: 'intermediate', group: 'Education', title: 'Intermediate / A-Level', description: 'Higher secondary qualification.',
        fields: [
            { key: 'interCertification', label: 'Certification', type: 'select' },
            { key: 'interBoard', label: 'Board', type: 'select' },
            { key: 'interPart1Year', label: 'Batch year', type: 'number', placeholder: 'YYYY' },
            { key: 'interPart2Year', label: '2nd year passing year', type: 'number', placeholder: 'YYYY' },
            { key: 'interObtained', label: 'Obtained marks', type: 'number' },
            { key: 'interTotal', label: 'Total marks', type: 'number' },
            { key: 'interPercentage', label: 'Percentage', compute: percentage('interObtained', 'interTotal') },
            { key: 'interMarksheet', label: 'Marksheet', type: 'file' },
            { key: 'interCertificate', label: 'Certificate', type: 'file' },
        ],
    },
    {
        id: 'undergrad', group: 'Education', title: 'Undergraduate qualification', description: 'Your computing degree details.',
        fields: [
            { key: 'ugInstitute', label: 'Institute', wide: true },
            { key: 'ugProgram', label: 'Program', placeholder: 'e.g. BS Computer Science' },
            { key: 'ugInstituteType', label: 'Institute type', type: 'select', options: ['Public', 'Private'] },
            { key: 'ugIntakeYear', label: 'Intake batch year', type: 'number', placeholder: 'YYYY' },
            { key: 'ugIntakeSession', label: 'Intake batch session', type: 'select', options: ['Fall', 'Spring'] },
            { key: 'ugPassingYear', label: 'Passing year', type: 'number', placeholder: 'YYYY' },
            { key: 'ugObtainedCgpa', label: 'Obtained CGPA', type: 'number', placeholder: 'e.g. 3.45', step: '0.01' },
            { key: 'ugTotalCgpa', label: 'Total CGPA', type: 'number', placeholder: 'e.g. 4.00', step: '0.01' },
            { key: 'ugHecAttested', label: 'HEC attested degree', type: 'select', options: ['Yes', 'No'] },
            { key: 'ugTicketNumber', label: 'HEC ticket number', when: (draft) => draft.ugHecAttested === 'Yes' },
            { key: 'ugTranscript1', label: 'Transcript — page 1', type: 'file' },
            { key: 'ugTranscript2', label: 'Transcript — page 2', type: 'file', optional: true },
            { key: 'ugDegree', label: 'Degree', type: 'file', wide: true },
        ],
    },
    { id: 'experience', group: 'Experience', title: 'Employment information', description: 'Tell us whether you are currently employed.', fields: [] },
    { id: 'review', group: 'Review application', title: 'Review application', description: 'Check everything carefully before submitting.', fields: [] },
]

const cpEducationStep: SubStep = {
    id: 'cp-education',
    group: 'Education',
    title: 'Computing qualification',
    description: 'Enter your BS or BA qualification. BA applicants must have completed a Master’s degree and provide its details and degree certificate.',
    fields: [
        { key: 'cpEducationRoute', label: 'Qualification route', type: 'select', options: ['BS', 'BA'] },
        { key: 'cpBsInstitute', label: 'BS university / institute', wide: true, when: (draft) => draft.cpEducationRoute === 'BS' },
        { key: 'cpBsProgram', label: 'BS program', when: (draft) => draft.cpEducationRoute === 'BS' },
        { key: 'cpBsPassingYear', label: 'BS completion year', type: 'number', placeholder: 'YYYY', when: (draft) => draft.cpEducationRoute === 'BS' },
        { key: 'cpUniversityAccredited', label: 'Is your university accredited by NCEAC? (temporary manual check)', type: 'select', options: ['Yes', 'No'], when: (draft) => draft.cpEducationRoute === 'BS' },
        { key: 'cpBsTranscript', label: 'BS transcript', type: 'file', when: (draft) => draft.cpEducationRoute === 'BS' },
        { key: 'cpBsDegree', label: 'BS degree certificate', type: 'file', when: (draft) => draft.cpEducationRoute === 'BS' },
        { key: 'cpBaInstitute', label: 'BA university / institute', wide: true, when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpBaProgram', label: 'BA program', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpBaPassingYear', label: 'BA completion year', type: 'number', placeholder: 'YYYY', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpBaTranscript', label: 'BA transcript', type: 'file', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpBaDegree', label: 'BA degree certificate', type: 'file', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpMastersInstitute', label: 'Master’s university / institute', wide: true, when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpMastersProgram', label: 'Master’s program', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpMastersPassingYear', label: 'Master’s completion year', type: 'number', placeholder: 'YYYY', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpMastersTranscript', label: 'Master’s transcript', type: 'file', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpMastersDegree', label: 'Master’s degree certificate', type: 'file', when: (draft) => draft.cpEducationRoute === 'BA' },
        { key: 'cpHecAttestedDegree', label: 'HEC-attested degree (if applicable)', type: 'file', optional: true, wide: true },
    ],
}

const cpApplicationSteps: SubStep[] = [
    ...subSteps.slice(0, 4),
    cpEducationStep,
    ...subSteps.slice(7),
]

const employmentTypeIds: Record<string, number> = { 'Full-time': 1, 'Part-time': 2, Temporary: 3 }
const employmentTypeNames: Record<number, string> = { 1: 'Full-time', 2: 'Part-time', 3: 'Temporary' }

const employedFields: FieldDef[] = [
    { key: 'empCompanyId', label: 'Employer name', type: 'select', wide: true },
    { key: 'empOtherEmployer', label: 'Other employer name', when: (draft) => draft.empCompanyId === '1000' },
    { key: 'empYears', label: 'Experience (years)', type: 'number', min: 0.5, step: '0.5' },
    { key: 'empDesignation', label: 'Designation' },
    { key: 'empType', label: 'Employment type', type: 'select', options: ['Full-time', 'Part-time', 'Temporary'] },
    { key: 'empContact', label: 'Contact number', type: 'tel', placeholder: '+92 300 0000000' },
    { key: 'empMinSalary', label: 'Minimum salary (PKR)', type: 'number' },
    { key: 'empMaxSalary', label: 'Maximum salary (PKR)', type: 'number' },
    { key: 'empJoining', label: 'Joining date', type: 'date' },
    { key: 'empLeaving', label: 'Leaving date', type: 'date', optional: true },
]

const unemployedFields: FieldDef[] = [
    { key: 'fypTitle', label: 'Final year project (FYP) title', wide: true },
]

const groups = ['Personal info', 'Education', 'Experience', 'Review application']

const cpExperienceFields: FieldDef[] = [
    { key: 'empYears', label: 'Relevant computing experience (total years)', type: 'number', min: 5, step: '0.5' },
    ...employedFields.filter((field) => field.key !== 'empYears'),
    { key: 'cpExperienceLetter', label: 'Experience letter', type: 'file' },
    { key: 'cpPcePassed', label: 'Have you passed the NCEAC PCE?', type: 'select', options: ['Yes', 'No'], when: (draft) => draft.cpEducationRoute === 'BA' || (draft.cpEducationRoute === 'BS' && draft.cpUniversityAccredited === 'No') },
    { key: 'cpPceResult', label: 'PCE result', type: 'file', when: (draft) => draft.cpPcePassed === 'Yes' && (draft.cpEducationRoute === 'BA' || (draft.cpEducationRoute === 'BS' && draft.cpUniversityAccredited === 'No')) },
]

function applicationSteps(membership: string) {
    return membership === 'Computing Professional' ? cpApplicationSteps : subSteps
}

function visibleFields(step: SubStep, draft: Draft, membership: string) {
    if (step.id === 'permanent' && draft.permanentSame === 'yes') return []
    if (step.id === 'experience') {
        if (membership === 'Computing Professional') {
            return cpExperienceFields
                .filter((field) => !field.when || field.when(draft))
                .map((field) => field.key === 'empYears' && draft.cpEducationRoute === 'BS' && draft.cpUniversityAccredited === 'No' && draft.cpPcePassed !== 'Yes'
                    ? { ...field, min: 7, label: 'Relevant computing experience (total years, minimum 7)' }
                    : field)
        }
        if (membership === 'Computing Associate') {
            return employedFields.map((field) => field.key === 'empYears'
                ? { ...field, min: associateExperienceMinimumYears, label: `Experience (years, minimum ${associateExperienceMinimumYears})` }
                : field)
        }
        return draft.employed === 'yes'
            ? employedFields.filter((field) => !field.when || field.when(draft))
            : draft.employed === 'no' ? unemployedFields : []
    }
    if (step.id === 'undergrad' && membership === 'Computing Associate') {
        return step.fields.map((field) => ({ ...field, optional: true }))
    }
    if (step.id === 'undergrad' && membership === 'Computing Graduate') {
        const graduateFields: FieldDef[] = []
        for (const field of step.fields) {
            if (field.when && !field.when(draft)) continue
            if (field.key === 'ugInstituteType') {
                graduateFields.push({ key: 'ugIsAffiliated', label: 'Is affiliated', type: 'select', options: ['Yes', 'No'] })
                if (draft.ugIsAffiliated === 'Yes') {
                    graduateFields.push({ key: 'ugDegreeAwardingInstitute', label: 'Degree Awarding Institute', type: 'select' })
                }
                continue
            }
            const fixedApplyDetailLabels: Record<string, string> = {
                ugInstitute: 'University',
                ugProgram: 'Program',
                ugIntakeYear: 'Batch',
                ugIntakeSession: 'Session',
                ugPassingYear: 'Completion year',
            }
            graduateFields.push({
                ...field,
                label: fixedApplyDetailLabels[field.key] ?? field.label,
                readOnly: field.key in fixedApplyDetailLabels,
            })
        }
        return graduateFields
    }
    return step.fields.filter((field) => !field.when || field.when(draft))
}

const displayValue = (field: FieldDef, draft: Draft) => {
    const value = (field.compute ? field.compute(draft) : field.key === 'empCompanyId' ? draft.empEmployer : draft[field.key]) || ''
    return value.startsWith('data:image/') ? 'Uploaded' : value || '—'
}

export function MembershipApplication({ membership, draft, readOnly = false, rejectionComment, onChange, onCancel, onSubmit, onLoadBasicInfo, onSaveBasicInfo, onLoadMailingInfo, onLoadMailingOptions, onSaveMailingInfo }: { membership: string; draft: Draft; readOnly?: boolean; rejectionComment?: string | null; onChange: (draft: Draft) => void; onCancel: () => void; onSubmit: () => void; onLoadBasicInfo: () => Promise<Draft>; onSaveBasicInfo: (draft: Draft) => Promise<void>; onLoadMailingInfo: () => Promise<MailingInfoLoad>; onLoadMailingOptions: (provinceId: string) => Promise<MailingLocationOptions>; onSaveMailingInfo: (draft: Draft) => Promise<void> }) {
    const [index, setIndex] = useState(0)
    const [completed, setCompleted] = useState<Set<string>>(new Set())
    const [declared, setDeclared] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [isLoadingProgress, setIsLoadingProgress] = useState(false)
    const [missingCgSteps, setMissingCgSteps] = useState(['Personal details', 'Mailing address', 'Domicile Address', 'Identity documents', 'Matric / O-Level', 'Intermediate / A-Level', 'Undergraduate qualification', 'Employment information'])
    const [savedCgAccreditation, setSavedCgAccreditation] = useState<boolean | null>(null)
    const [isCgApplicationSubmitted, setIsCgApplicationSubmitted] = useState(false)
    const [isLoadingBasicInfo, setIsLoadingBasicInfo] = useState(false)
    const [isLoadingMailingInfo, setIsLoadingMailingInfo] = useState(false)
    const [isLoadingMailingOptions, setIsLoadingMailingOptions] = useState(false)
    const [isLoadingDocuments, setIsLoadingDocuments] = useState(false)
    const [isLoadingEducation, setIsLoadingEducation] = useState(false)
    const [isLoadingEmployment, setIsLoadingEmployment] = useState(false)
    const [isLoadingGraduate, setIsLoadingGraduate] = useState(false)
    const [degreeAwardingOptions, setDegreeAwardingOptions] = useState<AddressOption[]>([])
    const [companyOptions, setCompanyOptions] = useState<AddressOption[]>([])
    const [boardOptions, setBoardOptions] = useState<AddressOption[]>([])
    const [matricProgramOptions, setMatricProgramOptions] = useState<AddressOption[]>([])
    const [intermediateProgramOptions, setIntermediateProgramOptions] = useState<AddressOption[]>([])
    const originalIdentityDocumentsRef = useRef<Record<string, string>>({})
    const originalEducationFilesRef = useRef<Record<string, string>>({})
    const originalGraduateFilesRef = useRef<Record<string, string>>({})
    const [mailingProvinceOptions, setMailingProvinceOptions] = useState<AddressOption[]>([])
    const [mailingDistrictOptions, setMailingDistrictOptions] = useState<AddressOption[]>([])
    const [mailingCityOptions, setMailingCityOptions] = useState<AddressOption[]>([])
    const [formError, setFormError] = useState('')
    const [isLoadingDomicile, setIsLoadingDomicile] = useState(false)
    const [domicileProvinceOptions, setDomicileProvinceOptions] = useState<AddressOption[]>([])
    const [domicileDistrictOptions, setDomicileDistrictOptions] = useState<AddressOption[]>([])
    const [domicileCityOptions, setDomicileCityOptions] = useState<AddressOption[]>([])
    const domicileOptionRequestRef = useRef(0)
    const [showSubmissionTypeDialog, setShowSubmissionTypeDialog] = useState(false)
    const [showCpEligibilityDialog, setShowCpEligibilityDialog] = useState(false)
    const [isSubmittingApplication, setIsSubmittingApplication] = useState(false)
    const [selectedMembershipTypeId, setSelectedMembershipTypeId] = useState(0)
    const [reviewData, setReviewData] = useState<ReviewApplicationData | null>(null)
    const [isLoadingReview, setIsLoadingReview] = useState(false)
    const headingRef = useRef<HTMLHeadingElement>(null)
    const draftRef = useRef(draft)
    const onChangeRef = useRef(onChange)
    const mailingOptionRequestRef = useRef(0)
    draftRef.current = draft
    onChangeRef.current = onChange
    const steps = applicationSteps(membership)
    const step = steps[index]
    useEffect(() => {
        if (membership !== 'Computing Graduate' || (step.id !== 'review' && !readOnly) || reviewData) return
        let active = true
        setIsLoadingReview(true)
        getReviewApplication()
            .then((data) => {
                if (active) setReviewData(data)
            })
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load review data.')
            })
            .finally(() => {
                if (active) setIsLoadingReview(false)
            })
        return () => { active = false }
    }, [step.id, membership, readOnly, reviewData])

    const handleMembershipTypeSelect = async (typeId: number) => {
        if (!declared) {
            setShowSubmissionTypeDialog(false)
            setFormError('Please accept the declaration before submitting your application.')
            return
        }
        setFormError('')
        setIsSubmittingApplication(true)
        setShowSubmissionTypeDialog(false)
        setSelectedMembershipTypeId(typeId)
        try {
            const response = await submitCgApplication({ membershipTypeId: typeId })
            if (response.isCpEligible) {
                setShowCpEligibilityDialog(true)
                setIsSubmittingApplication(false)
            } else {
                setFormError('')
                onSubmit()
            }
        } catch (error) {
            setFormError(error instanceof Error ? error.message : 'Unable to submit application. Please try again.')
            setShowSubmissionTypeDialog(true)
            setIsSubmittingApplication(false)
        }
    }

    const handleApplyForCp = () => {
        setShowCpEligibilityDialog(false)
        setFormError('CP membership is coming soon. Please check back later.')
    }

    const handleContinueWithCg = async () => {
        setFormError('')
        setShowCpEligibilityDialog(false)
        try {
            const response = await submitCgApplication({ membershipTypeId: selectedMembershipTypeId, continueWithCg: true })
            if (response.isCpEligible) {
                setFormError('Unable to submit application.')
                setShowCpEligibilityDialog(true)
                setIsSubmittingApplication(false)
            } else {
                setFormError('')
                onSubmit()
            }
        } catch (error) {
            setFormError(error instanceof Error ? error.message : 'Unable to submit application. Please try again.')
            setShowCpEligibilityDialog(true)
            setIsSubmittingApplication(false)
        }
    }

    const ReviewStepContent = () => {
        if (isLoadingReview) {
            return <p className="wizard-save-note" role="status">Loading all saved information…</p>
        }
        if (!reviewData) {
            return <p className="wizard-error" role="alert">Unable to load review data.</p>
        }

        const shown = (value: string | null | undefined) => value?.trim() || '—'
        const uploadStatus = (value: string | null | undefined) => value ? 'Uploaded' : 'Not uploaded'
        const isAccredited = reviewData.isAccredited === null ? '—' : reviewData.isAccredited ? 'Yes' : 'No'
        const employed = reviewData.isEmployed ? 'Yes' : 'No'

        return (
            <div className="review-content space-y-6">
                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Basic information</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Name: <strong>{shown(reviewData.applicantName)}</strong></div>
                        <div>Father’s name: <strong>{shown(reviewData.fatherName)}</strong></div>
                        <div>Mother’s name: <strong>{shown(reviewData.motherName)}</strong></div>
                        <div>CNIC / Passport: <strong>{shown(reviewData.cnic)}</strong></div>
                        <div>Date of birth: <strong>{shown(reviewData.dob)}</strong></div>
                        <div>Email: <strong>{shown(reviewData.email)}</strong></div>
                        <div>Nationality: <strong>{shown(reviewData.nationality)}</strong></div>
                        <div>Phone: <strong>{shown(reviewData.phoneNumber)}</strong></div>
                        <div>Religion: <strong>{shown(reviewData.religion)}</strong></div>
                        <div>Gender: <strong>{shown(reviewData.gender)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Mailing address</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Address: <strong>{shown(reviewData.address)}</strong></div>
                        <div>City: <strong>{shown(reviewData.city)}</strong></div>
                        <div>District: <strong>{shown(reviewData.district)}</strong></div>
                        <div>Province: <strong>{shown(reviewData.province)}</strong></div>
                        <div>Country: <strong>{shown(reviewData.country)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Domicile</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Address: <strong>{shown(reviewData.permanentAddress)}</strong></div>
                        <div>City: <strong>{shown(reviewData.domicileCity)}</strong></div>
                        <div>District: <strong>{shown(reviewData.domicileDistrict)}</strong></div>
                        <div>Province: <strong>{shown(reviewData.domicileProvince)}</strong></div>
                        <div>Country: <strong>{shown(reviewData.domicileCountry)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Documents</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Profile photo: <strong>{uploadStatus(reviewData.profilePhoto)}</strong></div>
                        <div>CNIC front: <strong>{uploadStatus(reviewData.cnicFrontSide)}</strong></div>
                        <div>CNIC back: <strong>{uploadStatus(reviewData.cnicBackSide)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Matric / O-Level</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Board: <strong>{shown(reviewData.matricBoardName)}</strong></div>
                        <div>Qualification: <strong>{shown(reviewData.matricCertificate)}</strong></div>
                        <div>Batch year: <strong>{shown(reviewData.matricBatchYear)}</strong></div>
                        <div>Passing year: <strong>{shown(reviewData.matricPassingYear)}</strong></div>
                        <div>Percentage: <strong>{shown(reviewData.matricPercentage)}</strong></div>
                        <div>Obtained marks: <strong>{shown(reviewData.matricObtainedMarks)}</strong></div>
                        <div>Total marks: <strong>{shown(reviewData.matricTotalmarks)}</strong></div>
                        <div>Marksheet: <strong>{uploadStatus(reviewData.matricMarksheetDocument)}</strong></div>
                        <div>Certificate: <strong>{uploadStatus(reviewData.matricCertificateDocument)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Intermediate / A-Level</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Board: <strong>{shown(reviewData.interBoardName)}</strong></div>
                        <div>Qualification: <strong>{shown(reviewData.interCertificate)}</strong></div>
                        <div>Batch year: <strong>{shown(reviewData.interBatchYear)}</strong></div>
                        <div>Passing year: <strong>{shown(reviewData.interPassingYear)}</strong></div>
                        <div>Percentage: <strong>{shown(reviewData.interPercentage)}</strong></div>
                        <div>Obtained marks: <strong>{shown(reviewData.interObtainedMarks)}</strong></div>
                        <div>Total marks: <strong>{shown(reviewData.interTotalmarks)}</strong></div>
                        <div>Marksheet: <strong>{uploadStatus(reviewData.interMarksheet)}</strong></div>
                        <div>Certificate: <strong>{uploadStatus(reviewData.intermediateCertificate)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Bachelor</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Institute: <strong>{shown(reviewData.institute)}</strong></div>
                        <div>Program: <strong>{shown(reviewData.programCat)}</strong></div>
                        <div>Institute type: <strong>{shown(reviewData.instituteType)}</strong></div>
                        <div>Degree-awarding institute: <strong>{shown(reviewData.degreeAwardingInstituteName)}</strong></div>
                        <div>Batch year: <strong>{shown(reviewData.intakeBatchYear)}</strong></div>
                        <div>Session: <strong>{shown(reviewData.intakeBatchSession)}</strong></div>
                        <div>Completion year: <strong>{shown(reviewData.passingYear)}</strong></div>
                        <div>Obtained CGPA: <strong>{shown(reviewData.cgpa)}</strong></div>
                        <div>Total CGPA: <strong>{shown(reviewData.totalCGPA)}</strong></div>
                        <div>NCEAC accredited: <strong>{isAccredited}</strong></div>
                        <div>HEC attested: <strong>{reviewData.isAttested ? 'Yes' : 'No'}</strong></div>
                        {reviewData.isTicketNumberRequired && <div>HEC ticket number: <strong>{shown(reviewData.ticketNumber)}</strong></div>}
                        <div>Transcript 1: <strong>{uploadStatus(reviewData.transcript1)}</strong></div>
                        <div>Transcript 2: <strong>{uploadStatus(reviewData.transcript2Optional)}</strong></div>
                        <div>Degree: <strong>{uploadStatus(reviewData.degree)}</strong></div>
                    </div>
                </section>

                <section className="review-section">
                    <h3 className="text-lg font-semibold mb-3">Employment</h3>
                    <div className="grid grid-cols-2 gap-4 text-sm">
                        <div>Currently employed: <strong>{employed}</strong></div>
                        <div>Employer: <strong>{shown(reviewData.companyName || reviewData.otherCompanyName)}</strong></div>
                        <div>FYP title: <strong>{shown(reviewData.fypProjectName)}</strong></div>
                        <div>Employment type: <strong>{shown(reviewData.employmentType)}</strong></div>
                        <div>Designation: <strong>{shown(reviewData.designation)}</strong></div>
                        <div>Contact number: <strong>{shown(reviewData.contactNo)}</strong></div>
                        <div>Experience: <strong>{reviewData.experience == null ? '—' : reviewData.experience}</strong></div>
                        <div>Minimum salary: <strong>{reviewData.minSalary || '—'}</strong></div>
                        <div>Maximum salary: <strong>{reviewData.maxSalary || '—'}</strong></div>
                        <div>Joining date: <strong>{shown(reviewData.joiningDate)}</strong></div>
                        <div>Leaving date: <strong>{shown(reviewData.leavingDate)}</strong></div>
                    </div>
                </section>
            </div>
        )
    }

    useEffect(() => {
        if (membership !== 'Computing Graduate') return
        let active = true
        setIsLoadingProgress(true)
        getCgApplicationProgress()
            .then((progress) => {
                if (!active) return
                setCompleted(new Set(Object.entries(progress.steps).filter(([, isComplete]) => isComplete).map(([stepId]) => stepId)))
                setMissingCgSteps(progress.missingSteps)
                setSavedCgAccreditation(progress.isAccredited)
                setIsCgApplicationSubmitted(progress.isSubmitted)
            })
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load saved application progress.')
            })
            .finally(() => {
                if (active) setIsLoadingProgress(false)
            })
        return () => { active = false }
    }, [membership])

    useEffect(() => {
        if (membership !== 'Computing Graduate') return
        let active = true
        setIsLoadingBasicInfo(true)
        onLoadBasicInfo()
            .then((savedInfo) => {
                if (active) onChangeRef.current({ ...draftRef.current, ...savedInfo })
            })
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load basic information.')
            })
            .finally(() => {
                if (active) setIsLoadingBasicInfo(false)
            })

        return () => { active = false }
    }, [membership, onLoadBasicInfo])

    useEffect(() => {
        if (membership !== 'Computing Graduate' || step.id !== 'mailing') return
        let active = true
        setIsLoadingMailingInfo(true)
        setFormError('')
        onLoadMailingInfo()
            .then((savedInfo) => {
                if (!active) return
                onChangeRef.current({ ...draftRef.current, ...savedInfo.draft })
                setMailingProvinceOptions(savedInfo.provinces)
                setMailingDistrictOptions(savedInfo.districts)
                setMailingCityOptions(savedInfo.cities)
            })
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load mailing information.')
            })
            .finally(() => {
                if (active) setIsLoadingMailingInfo(false)
            })

        return () => { active = false }
    }, [membership, step.id, onLoadMailingInfo])

    useEffect(() => {
        if (membership !== 'Computing Graduate' || step.id !== 'documents') return
        let active = true
        setIsLoadingDocuments(true)
        setFormError('')

        getIdentityDocuments()
            .then((saved) => {
                if (!active) return
                const savedDraft = {
                    docPhoto: saved.profilePhoto ?? '',
                    docCnicFront: saved.cnicFrontSide ?? '',
                    docCnicBack: saved.cnicBackSide ?? '',
                }
                originalIdentityDocumentsRef.current = savedDraft
                onChangeRef.current({ ...draftRef.current, ...savedDraft })
            })
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load saved identity documents.')
            })
            .finally(() => {
                if (active) setIsLoadingDocuments(false)
            })

        return () => { active = false }
    }, [membership, step.id])

    useEffect(() => {
        if (membership !== 'Computing Graduate' || !['matric', 'intermediate'].includes(step.id)) return
        let active = true
        setIsLoadingEducation(true)
        setFormError('')

        const load = async () => {
            const lookups = await getCgEducationLookups()
            const saved = step.id === 'matric'
                ? await getMatricInformation()
                : await getIntermediateInformation()
            if (!active) return
            setBoardOptions(lookups.boards)
            setMatricProgramOptions(lookups.matricProgramCategories)
            setIntermediateProgramOptions(lookups.intermediateProgramCategories)

            const values: Draft = step.id === 'matric'
                ? {
                    matricBoard: saved.boardNameID > 0 ? String(saved.boardNameID) : '',
                    matricCertification: saved.certificateID > 0 ? String(saved.certificateID) : '',
                    matricBatchYear: saved.batchYearID > 0 ? String(saved.batchYearID) : '',
                    matricYear: saved.passingYearID > 0 ? String(saved.passingYearID) : '',
                    matricObtained: saved.obtainedMarks > 0 ? String(saved.obtainedMarks) : '',
                    matricTotal: saved.totalmarks > 0 ? String(saved.totalmarks) : '',
                    matricMarksheet: saved.marksheetFile ?? '',
                    matricCertificate: saved.certificateFile ?? '',
                }
                : {
                    interBoard: saved.boardNameID > 0 ? String(saved.boardNameID) : '',
                    interCertification: saved.certificateID > 0 ? String(saved.certificateID) : '',
                    interPart1Year: saved.batchYearID > 0 ? String(saved.batchYearID) : '',
                    interPart2Year: saved.passingYearID > 0 ? String(saved.passingYearID) : '',
                    interObtained: saved.obtainedMarks > 0 ? String(saved.obtainedMarks) : '',
                    interTotal: saved.totalmarks > 0 ? String(saved.totalmarks) : '',
                    interMarksheet: saved.marksheetFile ?? '',
                    interCertificate: saved.certificateFile ?? '',
                }
            const fileValues: Record<string, string> = step.id === 'matric'
                ? { matricMarksheet: values.matricMarksheet ?? '', matricCertificate: values.matricCertificate ?? '' }
                : { interMarksheet: values.interMarksheet ?? '', interCertificate: values.interCertificate ?? '' }
            originalEducationFilesRef.current = { ...originalEducationFilesRef.current, ...fileValues }
            onChangeRef.current({ ...draftRef.current, ...values })
        }

        load()
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load education information.')
            })
            .finally(() => {
                if (active) setIsLoadingEducation(false)
            })

        return () => {
            active = false
            setIsLoadingEducation(false)
        }
    }, [membership, step.id])

    useEffect(() => {
        if (membership !== 'Computing Graduate' || step.id !== 'experience') return
        let active = true
        setIsLoadingEmployment(true)
        setFormError('')

        Promise.all([getCgEmploymentInformation(), getCgEmploymentCompanies()])
            .then(([saved, companies]) => {
                if (!active) return
                setCompanyOptions([...companies, { id: 1000, name: 'Other' }])
                if (!saved.isDone) return
                onChangeRef.current({
                    ...draftRef.current,
                    employed: saved.isEmployed === true ? 'yes' : 'no',
                    empCompanyId: saved.otherCompanyName ? '1000' : saved.companyId > 0 ? String(saved.companyId) : '',
                    empEmployer: saved.otherCompanyName ? 'Other' : saved.companyName ?? '',
                    empOtherEmployer: saved.otherCompanyName ?? '',
                    empYears: saved.experience ? String(saved.experience) : '',
                    empDesignation: saved.designation ?? '',
                    empType: employmentTypeNames[saved.employmentTypeId] ?? '',
                    empContact: saved.contactNo ?? '',
                    empMinSalary: saved.minSalary ? String(saved.minSalary) : '',
                    empMaxSalary: saved.maxSalary ? String(saved.maxSalary) : '',
                    empJoining: saved.joiningDate?.slice(0, 10) ?? '',
                    empLeaving: saved.leavingDate?.slice(0, 10) ?? '',
                    fypTitle: saved.fypProjectName ?? '',
                })
            })
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load employment information.')
            })
            .finally(() => {
                if (active) setIsLoadingEmployment(false)
            })

        return () => {
            active = false
            setIsLoadingEmployment(false)
        }
    }, [membership, step.id])

    useEffect(() => {
        if (membership !== 'Computing Graduate' || step.id !== 'undergrad') return
        let active = true
        setIsLoadingGraduate(true)
        setFormError('')

        const load = async () => {
            const [saved, degreeAwardingInstitutes] = await Promise.all([
                getCgGraduateInformation(),
                getDegreeAwardingInstitutes(),
            ])
            if (!active) return
            setDegreeAwardingOptions(degreeAwardingInstitutes)
            const fileValues = {
                ugTranscript1: saved.transcript1 ?? '',
                ugTranscript2: saved.transcript2 ?? '',
                ugDegree: saved.degree ?? '',
            }
            originalGraduateFilesRef.current = fileValues
            onChangeRef.current({
                ...draftRef.current,
                ugInstituteID: String(saved.instituteID),
                ugProgramCategoryID: String(saved.programCategoryID),
                ugBatchYearID: String(saved.intakeBatchYearID),
                ugSessionID: String(saved.intakeBatchSessionID),
                ugCompletionYearID: String(saved.completionYear),
                ugInstitute: saved.institute ?? '',
                ugProgram: saved.programCat ?? '',
                ugIntakeYear: saved.intakeBatchYear ?? '',
                ugIntakeSession: saved.intakeBatchSession ?? '',
                ugPassingYear: saved.passingYear ?? '',
                ugIsAffiliated: saved.isAffiliated ? 'Yes' : 'No',
                nceacAccredited: saved.isAccredited ? 'yes' : 'no',
                ugDegreeAwardingInstitute: saved.degreeAwardingInstituteID ? String(saved.degreeAwardingInstituteID) : '',
                ugObtainedCgpa: saved.obtainedCGPA > 0 ? String(saved.obtainedCGPA) : '',
                ugTotalCgpa: saved.totalCGPA > 0 ? String(saved.totalCGPA) : '',
                ugHecAttested: saved.isAttested ? 'Yes' : 'No',
                ugTicketNumber: saved.ticketNumber ?? '',
                ...fileValues,
                ugLocked: saved.isLocked ? 'true' : '',
            })
        }

        load()
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load saved Bachelor information.')
            })
            .finally(() => {
                if (active) setIsLoadingGraduate(false)
            })

        return () => {
            active = false
            setIsLoadingGraduate(false)
        }
    }, [membership, step.id])

    useEffect(() => {
        if (membership !== 'Computing Graduate' || step.id !== 'permanent') return
        let active = true
        setIsLoadingDomicile(true)
        setFormError('')

        const load = async () => {
            const [saved, provinceList] = await Promise.all([getDomicileInformation(), getMailingProvinces()])
            const provinceId = saved.domicileProvinceID
            const [districts, cities] = provinceId > 0
                ? await Promise.all([getMailingDistricts(provinceId), getMailingCities(provinceId)])
                : [[], []]
            if (!active) return
            const text = (id: number) => (id > 0 ? String(id) : '')
            onChangeRef.current({
                ...draftRef.current,
                permanentProvince: text(provinceId),
                permanentDistrict: text(saved.districtID),
                permanentCity: text(saved.cityID),
                permanentAddress: saved.permanentAddress ?? '',
                domicileLocked: saved.isLocked ? 'true' : '',
            })
            setDomicileProvinceOptions(provinceList)
            setDomicileDistrictOptions(districts)
            setDomicileCityOptions(cities)
        }

        load()
            .catch((error: unknown) => {
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load domicile address.')
            })
            .finally(() => {
                if (active) setIsLoadingDomicile(false)
            })

        return () => { active = false }
    }, [membership, step.id])

    const saveIdentityDocumentChanges = async () => {
        const toUpload = (key: string) => {
            const value = draft[key] ?? ''
            if (!value.startsWith('data:image/') || value === originalIdentityDocumentsRef.current[key])
                return { data: null, contentType: null }
            const match = /^data:(image\/(?:jpeg|png));base64,([A-Za-z0-9+/=]+)$/.exec(value)
            return match ? { data: match[2], contentType: match[1] } : { data: null, contentType: null }
        }
        const photo = toUpload('docPhoto')
        const cnicFront = toUpload('docCnicFront')
        const cnicBack = toUpload('docCnicBack')
        await saveIdentityDocuments({
            applicantPhoto: photo.data,
            applicantPhotoContentType: photo.contentType,
            cnicFront: cnicFront.data,
            cnicFrontContentType: cnicFront.contentType,
            cnicBack: cnicBack.data,
            cnicBackContentType: cnicBack.contentType,
        })
    }

    const saveGraduateInformation = async () => {
        const toUpload = (key: string) => {
            const value = draft[key] ?? ''
            if (!value.startsWith('data:image/') || value === originalGraduateFilesRef.current[key])
                return { data: null, contentType: null }
            const match = /^data:(image\/(?:jpeg|png));base64,([A-Za-z0-9+/=]+)$/.exec(value)
            return match ? { data: match[2], contentType: match[1] } : { data: null, contentType: null }
        }
        const transcript1 = toUpload('ugTranscript1')
        const transcript2 = toUpload('ugTranscript2')
        const degree = toUpload('ugDegree')
        const isAttested = draft.ugHecAttested === 'Yes'
        const ticketNumber = (draft.ugTicketNumber || '').trim()
        if (isAttested && !ticketNumber) {
            throw new Error('HEC ticket number is required when the degree is HEC-attested.')
        }
        await saveCgGraduateInformation({
            InstituteID: Number(draft.ugInstituteID),
            ProgramCatID: Number(draft.ugProgramCategoryID),
            IntakeBatchYearID: Number(draft.ugBatchYearID),
            IntakeBatchSessionID: Number(draft.ugSessionID),
            PassingYearID: Number(draft.ugCompletionYearID),
            ObtainedCGPA: Number(draft.ugObtainedCgpa),
            TotalCGPA: Number(draft.ugTotalCgpa),
            IsAttested: isAttested,
            TicketNumber: ticketNumber || null,
            IsAffiliated: draft.ugIsAffiliated === 'Yes',
            DegreeAwardingInstituteID: draft.ugIsAffiliated === 'Yes' ? Number(draft.ugDegreeAwardingInstitute) : null,
            Transcript1: transcript1.data,
            Transcript1ContentType: transcript1.contentType,
            Transcript2: transcript2.data,
            Transcript2ContentType: transcript2.contentType,
            Degree: degree.data,
            DegreeContentType: degree.contentType,
        })
    }

    const saveEducationInformation = async (targetStep: 'matric' | 'intermediate') => {
        const matric = targetStep === 'matric'
        const keys = matric
            ? { board: 'matricBoard', category: 'matricCertification', batch: 'matricBatchYear', passing: 'matricYear', total: 'matricTotal', obtained: 'matricObtained', marksheet: 'matricMarksheet', certificate: 'matricCertificate' }
            : { board: 'interBoard', category: 'interCertification', batch: 'interPart1Year', passing: 'interPart2Year', total: 'interTotal', obtained: 'interObtained', marksheet: 'interMarksheet', certificate: 'interCertificate' }
        const toUpload = (key: string) => {
            const value = draft[key] ?? ''
            if (!value.startsWith('data:image/') || value === originalEducationFilesRef.current[key])
                return { data: null, contentType: null }
            const match = /^data:(image\/(?:jpeg|png));base64,([A-Za-z0-9+/=]+)$/.exec(value)
            return match ? { data: match[2], contentType: match[1] } : { data: null, contentType: null }
        }
        const marksheet = toUpload(keys.marksheet)
        const certificate = toUpload(keys.certificate)
        const totalMarks = Number(draft[keys.total])
        const obtainedMarks = Number(draft[keys.obtained])
        const payload = {
            BoardNameID: Number(draft[keys.board]),
            CertificateID: Number(draft[keys.category]),
            BatchYearID: Number(draft[keys.batch]),
            PassingYearID: Number(draft[keys.passing]),
            Percentage: totalMarks > 0 ? (obtainedMarks / totalMarks) * 100 : 0,
            Totalmarks: totalMarks,
            ObtainedMarks: obtainedMarks,
            MarksheetFile: marksheet.data,
            MarksheetContentType: marksheet.contentType,
            CertificateFile: certificate.data,
            CertificateContentType: certificate.contentType,
        }
        if (matric) await saveMatricInformation(payload)
        else await saveIntermediateInformation(payload)
    }

    const setDomicileProvince = (provinceId: string) => {
        onChange({ ...draft, permanentProvince: provinceId, permanentDistrict: '', permanentCity: '' })
        setDomicileDistrictOptions([])
        setDomicileCityOptions([])
        const requestId = ++domicileOptionRequestRef.current
        if (!provinceId) return

        Promise.all([getMailingDistricts(Number(provinceId)), getMailingCities(Number(provinceId))])
            .then(([districts, cities]) => {
                if (requestId !== domicileOptionRequestRef.current) return
                setDomicileDistrictOptions(districts)
                setDomicileCityOptions(cities)
            })
            .catch((error: unknown) => {
                if (requestId === domicileOptionRequestRef.current)
                    setFormError(error instanceof Error ? error.message : 'Unable to load districts and cities.')
            })
    }

    const saveDomicile = async () => {
        if (draft.domicileLocked === 'true') return
        if (draft.applicantType === 'Foreigner') throw new Error('Foreigner domicile addresses are not supported yet.')

        let address = draft.permanentAddress ?? ''
        let provinceId = Number(draft.permanentProvince || 0)
        let districtId = Number(draft.permanentDistrict || 0)
        let cityId = Number(draft.permanentCity || 0)

        if (draft.permanentSame === 'yes') {
            const mailing = await getMailingInformation()
            if (!mailing.address) throw new Error('Save your mailing address first.')
            address = mailing.address
            provinceId = mailing.provinceID
            districtId = mailing.districtID
            cityId = mailing.cityID
        }

        await saveDomicileInformation({
            PermanentAddress: address,
            CityID: cityId,
            DistrictID: districtId,
            DomicileProvinceID: provinceId,
            CountryID: 165,
            IsPakistani: true,
        })
    }

    const set = (key: string, value: string) => {
        if (membership === 'Computing Graduate' && key.startsWith('ug')) {
            setCompleted((current) => {
                const next = new Set(current)
                next.delete('undergrad')
                return next
            })
        }
        if (key === 'empCompanyId') {
            const selectedCompany = companyOptions.find((company) => String(company.id) === value)
            onChange({
                ...draft,
                empCompanyId: value,
                empEmployer: selectedCompany?.name ?? '',
            })
            return
        }
        onChange({
            ...draft,
            [key]: value,
            ...(membership === 'Computing Graduate' && key === 'applicantType' && value === 'Pakistani' ? { nationality: 'Pakistani' } : {}),
            ...(key === 'ugIsAffiliated' && value === 'No' ? { ugDegreeAwardingInstitute: '' } : {}),
        })
    }
    const setMailingProvince = (provinceId: string) => {
        onChange({ ...draft, mailingProvince: provinceId, mailingDistrict: '', mailingCity: '' })
        setMailingDistrictOptions([])
        setMailingCityOptions([])
        const requestId = ++mailingOptionRequestRef.current
        if (!provinceId) return

        setIsLoadingMailingOptions(true)
        setFormError('')
        onLoadMailingOptions(provinceId)
            .then((options) => {
                if (requestId !== mailingOptionRequestRef.current) return
                setMailingDistrictOptions(options.districts)
                setMailingCityOptions(options.cities)
            })
            .catch((error: unknown) => {
                if (requestId === mailingOptionRequestRef.current)
                    setFormError(error instanceof Error ? error.message : 'Unable to load districts and cities.')
            })
            .finally(() => {
                if (requestId === mailingOptionRequestRef.current) setIsLoadingMailingOptions(false)
            })
    }

    const goTo = (next: number) => {
        setIndex(next)
        setFormError('')
        requestAnimationFrame(() => headingRef.current?.focus())
        window.scrollTo({ top: 0, behavior: 'smooth' })
    }

    const validateStep = (targetStep: SubStep = step) => {
        if (targetStep.id === 'personal' && membership === 'Computing Graduate') {
            const dob = draft.dob ?? ''
            if (!dob || dob.startsWith('0001-01-01') || !Number.isFinite(Date.parse(dob)) || new Date(dob) > new Date()) {
                return 'Enter a real date of birth before continuing.'
            }
            if (Number(dob.slice(0, 4)) > new Date().getFullYear() - 15) {
                return 'You must be at least 15 years old.'
            }
        }

        const invalidNumber = visibleFields(targetStep, draft, membership).find((field) =>
            field.type === 'number' && draft[field.key] !== undefined && draft[field.key] !== '' && Number(draft[field.key]) < (field.min ?? 0),
        )
        if (invalidNumber) return `${invalidNumber.label} must be at least ${invalidNumber.min ?? 0}.`
        if (targetStep.id === 'cp-education' && draft.cpEducationRoute === 'BA') {
            const mastersYear = Number(draft.cpMastersPassingYear)
            if (!Number.isInteger(mastersYear) || mastersYear < 1900 || mastersYear > new Date().getFullYear()) {
                return 'Enter a valid completion year for your completed Master’s degree.'
            }
        }
        if (targetStep.id === 'matric' && Number(draft.matricObtained) > Number(draft.matricTotal)) return 'Obtained marks cannot be more than total marks.'
        if (targetStep.id === 'intermediate' && Number(draft.interObtained) > Number(draft.interTotal)) return 'Obtained marks cannot be more than total marks.'
        if (targetStep.id === 'undergrad' && Number(draft.ugObtainedCgpa) > Number(draft.ugTotalCgpa)) return 'Obtained CGPA cannot be more than total CGPA.'
        if (targetStep.id === 'undergrad' && membership === 'Computing Graduate' && draft.ugIsAffiliated === 'Yes' && !draft.ugDegreeAwardingInstitute) return 'Choose a Degree Awarding Institute for an affiliated university.'
        if (targetStep.id === 'experience' && membership === 'Computing Professional') {
            const minimumYears = draft.cpEducationRoute === 'BS' && draft.cpUniversityAccredited === 'No' && draft.cpPcePassed !== 'Yes' ? 7 : 5
            if (!Number.isFinite(Number(draft.empYears)) || Number(draft.empYears) < minimumYears) {
                return minimumYears === 7
                    ? 'Applicants from non-accredited BS programs without a PCE pass need at least 7 years of relevant computing experience.'
                    : 'Computing Professional applicants need at least 5 years of relevant computing experience.'
            }
            if (draft.cpEducationRoute === 'BA' && Number(draft.empYears) < 7 && draft.cpPcePassed !== 'Yes') {
                return 'With a BA and completed Master’s degree, you need 7 years of experience or at least 5 years plus a passed PCE result.'
            }
            if (Number(draft.empMinSalary) > Number(draft.empMaxSalary)) return 'Minimum salary cannot be more than maximum salary.'
            if (draft.empLeaving && draft.empLeaving < draft.empJoining) return 'Leaving date cannot be before the joining date.'
        }
        if (targetStep.id === 'experience' && (membership === 'Computing Associate' || draft.employed === 'yes')) {
            if (membership === 'Computing Associate' && (!Number.isFinite(Number(draft.empYears)) || Number(draft.empYears) < associateExperienceMinimumYears)) {
                return `Computing Associate applicants must have at least ${associateExperienceMinimumYears} years of experience.`
            }
            if (Number(draft.empMinSalary) > Number(draft.empMaxSalary)) return 'Minimum salary cannot be more than maximum salary.'
            if (draft.empLeaving && draft.empLeaving < draft.empJoining) return 'Leaving date cannot be before the joining date.'
        }
        return ''
    }

    const validateApplication = () => {
        if (membership === 'Computing Graduate' && !draft.employed) return 'Tell us whether you are currently employed.'
        const missingField = steps.slice(0, -1)
            .flatMap((item) => visibleFields(item, draft, membership))
            .find((field) => !field.optional && !field.compute && !(draft[field.key] ?? '').trim())
        if (missingField) return `Complete the required field: ${missingField.label}.`
        for (const item of steps.slice(0, -1)) {
            const error = validateStep(item)
            if (error) return error
        }
        return ''
    }

    const handleContinue = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault()
        if (isLoadingProgress || isLoadingBasicInfo || isLoadingMailingInfo || isLoadingMailingOptions || isLoadingDomicile || isLoadingDocuments || isLoadingEducation || isLoadingEmployment || isLoadingGraduate || isLoadingReview) return
        if (step.id === 'review') {
            if (membership === 'Computing Graduate' && isCgApplicationSubmitted) {
                setFormError('Your application has already been submitted. You cannot submit it again.')
                return
            }
            if (membership === 'Computing Graduate' && missingCgSteps.length > 0) {
                setFormError(`Complete these steps before submitting: ${missingCgSteps.join(', ')}.`)
                return
            }
            const error = membership === 'Computing Graduate' ? '' : validateApplication()
            if (error) {
                setFormError(error)
                return
            }
            if (membership === 'Computing Graduate' || declared) {
                setFormError('')
                setShowSubmissionTypeDialog(true)
            }
            return
        }
        const error = validateStep()
        if (error) {
            setFormError(error)
            return
        }
        if (step.id === 'personal' && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                await onSaveBasicInfo(draft)
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save basic information.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if (step.id === 'mailing' && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                await onSaveMailingInfo(draft)
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save mailing information.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if (step.id === 'permanent' && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                await saveDomicile()
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save domicile address.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if (step.id === 'documents' && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                await saveIdentityDocumentChanges()
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save identity documents.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if ((step.id === 'matric' || step.id === 'intermediate') && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                await saveEducationInformation(step.id)
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save education information.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if (step.id === 'undergrad' && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                await saveGraduateInformation()
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save graduate information.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if (step.id === 'experience' && membership === 'Computing Graduate') {
            setIsSaving(true)
            setFormError('')
            try {
                const isEmployed = draft.employed === 'yes'
                const employmentTypeId = employmentTypeIds[draft.empType] ?? 0
                await saveCgEmploymentInformation({
                    CompanyId: isEmployed ? Number(draft.empCompanyId) : 26,
                    CompanyName: null,
                    OtherCompanyName: isEmployed && draft.empCompanyId === '1000' ? draft.empOtherEmployer.trim() || null : null,
                    FYPProjectName: isEmployed ? null : draft.fypTitle.trim() || null,
                    EmploymentTypeId: isEmployed ? employmentTypeId : 0,
                    Designation: isEmployed ? draft.empDesignation.trim() || null : null,
                    ContactNo: isEmployed ? draft.empContact.trim() || null : null,
                    MaxSalary: isEmployed ? Number(draft.empMaxSalary) : 0,
                    MinSalary: isEmployed ? Number(draft.empMinSalary) : 0,
                    joiningDate: isEmployed ? draft.empJoining || null : null,
                    leavingDate: isEmployed ? draft.empLeaving || null : null,
                    Experience: isEmployed ? Number(draft.empYears) : 0,
                    IsEmployed: isEmployed,
                    IsDone: true,
                })
            } catch (saveError) {
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save employment information.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        if (membership === 'Computing Graduate') {
            setIsLoadingProgress(true)
            try {
                const progress = await getCgApplicationProgress()
                setCompleted(new Set(Object.entries(progress.steps).filter(([, isComplete]) => isComplete).map(([stepId]) => stepId)))
                setMissingCgSteps(progress.missingSteps)
                setSavedCgAccreditation(progress.isAccredited)
                setIsCgApplicationSubmitted(progress.isSubmitted)
            } catch (error) {
                setFormError(error instanceof Error ? error.message : 'Unable to refresh saved application progress.')
                return
            } finally {
                setIsLoadingProgress(false)
            }
        } else {
            setCompleted((current) => new Set(current).add(step.id))
        }
        goTo(index + 1)
    }

    const progress = Math.round((completed.size / (steps.length - 1)) * 100)
    const fields = visibleFields(step, draft, membership)
    const stepDescription = step.id === 'undergrad' && membership === 'Computing Associate'
        ? "Bachelor's degree or diploma details are optional for Computing Associate applicants."
        : step.id === 'experience' && membership === 'Computing Associate'
            ? `At least ${associateExperienceMinimumYears} years of professional experience is required for Computing Associate applicants.`
            : step.id === 'experience' && membership === 'Computing Professional'
                ? 'Enter your total relevant computing experience and upload the supporting experience letter. Provide PCE details if you are using that eligibility route.'
                : step.id === 'cp-education' && draft.cpEducationRoute === 'BS'
                    ? `${step.description} Until the backend lookup is connected, choose the university’s accreditation status manually.`
                    : step.description

    if (readOnly) {
        return (
            <section className="panel submitted-application-view">
                <div className="panel-heading">
                    <div><h2>Submitted application details</h2><p>This form is view-only because the application has been submitted.</p></div>
                </div>
                {membership === 'Computing Graduate'
                    ? <ReviewStepContent />
                    : <ReviewSummary draft={draft} membership={membership} steps={steps} readOnly savedCgAccreditation={savedCgAccreditation} />}
                <div className="wizard-actions">
                    <span className="wizard-save-note"><ShieldCheck size={14} /> Submitted application · View only</span>
                    <button type="button" className="button-secondary" onClick={onCancel}><ArrowLeft size={15} /> Back to overview</button>
                </div>
            </section>
        )
    }

    return (
        <>
            {rejectionComment !== undefined && (
                <p className="wizard-error cg-rejection-notice" role="alert">
                    Application verification rejected: {rejectionComment?.trim() || 'No rejection reason was provided.'}
                </p>
            )}
            <div className="wizard">
            <aside className="wizard-rail" aria-label="Application steps">
                <div className="wizard-rail-head">
                    <span className="eyebrow">{membership.toUpperCase()}</span>
                    <strong>Application</strong>
                    <div className="wizard-progress" aria-label={`${progress}% complete`}><span style={{ width: `${progress}%` }} /></div>
                    <small>{progress}% complete</small>
                </div>
                <ol className="wizard-groups">
                    {groups.map((group, groupIndex) => {
                        const items = steps.map((item, itemIndex) => ({ item, itemIndex })).filter(({ item }) => item.group === group)
                        const groupDone = items.every(({ item }) => completed.has(item.id))
                        const groupActive = step.group === group
                        const showChildren = items.length > 1 || items[0].item.title !== group
                        return (
                            <li key={group} className={`wizard-group ${groupActive ? 'active' : ''} ${groupDone ? 'done' : ''}`}>
                                <button type="button" className="wizard-group-title" disabled={membership === 'Computing Graduate' && step.id === 'undergrad' && !completed.has('undergrad') && items[0].itemIndex > index} onClick={() => goTo(items[0].itemIndex)} aria-current={groupActive && !showChildren ? 'step' : undefined}>
                                    <span className="wizard-dot">{groupDone ? <Check size={12} /> : groupIndex + 1}</span>{group}
                                </button>
                                {showChildren && (
                                    <ul>
                                        {items.map(({ item, itemIndex }) => (
                                            <li key={item.id}>
                                                <button type="button" className={`wizard-sub ${itemIndex === index ? 'current' : ''} ${completed.has(item.id) ? 'done' : ''}`} disabled={membership === 'Computing Graduate' && step.id === 'undergrad' && !completed.has('undergrad') && itemIndex > index} onClick={() => goTo(itemIndex)} aria-current={itemIndex === index ? 'step' : undefined}>
                                                    {completed.has(item.id) ? <Check size={12} /> : <span className="wizard-sub-dot" />}{item.title}
                                                </button>
                                            </li>
                                        ))}
                                    </ul>
                                )}
                            </li>
                        )
                    })}
                </ol>
            </aside>

            <form className="panel wizard-panel" onSubmit={handleContinue} key={step.id}>
                <div className="wizard-panel-head">
                    <span className="eyebrow">{step.group.toUpperCase()} · STEP {index + 1} OF {steps.length}</span>
                    <h2 ref={headingRef} tabIndex={-1}>{step.title}</h2>
                    <p>{stepDescription}</p>
                </div>

                {step.id === 'permanent' && (
                    <label className="wizard-check">
                        <input type="checkbox" checked={draft.permanentSame === 'yes'} onChange={(event) => set('permanentSame', event.target.checked ? 'yes' : '')} />
                        <span>My domicile address is the same as my mailing address</span>
                    </label>
                )}

                {step.id === 'experience' && membership === 'Computing Graduate' && (
                    <fieldset className="wizard-choice">
                        <legend>Are you currently employed?</legend>
                        {['yes', 'no'].map((value) => (
                            <label key={value} className={`wizard-choice-option ${draft.employed === value ? 'selected' : ''}`}>
                                <input type="radio" name="employed" value={value} required checked={draft.employed === value} onChange={() => set('employed', value)} />
                                <span className="radio-check">{draft.employed === value && <Check size={12} />}</span>
                                <span><strong>{value === 'yes' ? 'Yes' : 'No'}</strong><small>{value === 'yes' ? 'I am currently working in a role' : 'I will share my final year project instead'}</small></span>
                            </label>
                        ))}
                    </fieldset>
                )}

                {step.id === 'review' && membership !== 'Computing Graduate' ? (
                    <ReviewSummary draft={draft} membership={membership} steps={steps} onEdit={goTo} savedCgAccreditation={savedCgAccreditation} />
                ) : step.id !== 'review' ? (
                    fields.length > 0 && (
                        <div className="wizard-grid">
                            {fields.map((field) => {
                                const lockKey: Record<string, string> = {
                                    fullName: 'applicantNameLocked',
                                    cnic: 'cnicLocked',
                                    passport: 'passportNumberLocked',
                                    email: 'emailLocked',
                                    applicantType: 'applicantTypeLocked',
                                }
                                const locked = step.id === 'personal' && membership === 'Computing Graduate' && draft[lockKey[field.key] ?? ''] === 'true'
                                const mailingOptions = field.key === 'mailingProvince'
                                    ? mailingProvinceOptions
                                    : field.key === 'mailingDistrict'
                                        ? mailingDistrictOptions
                                        : field.key === 'mailingCity'
                                            ? mailingCityOptions
                                            : field.key === 'permanentProvince'
                                                ? domicileProvinceOptions
                                                : field.key === 'permanentDistrict'
                                                    ? domicileDistrictOptions
                                                    : field.key === 'permanentCity'
                                                        ? domicileCityOptions
                                                        : undefined
                                const educationOptions = field.key === 'matricBoard' || field.key === 'interBoard'
                                    ? boardOptions
                                    : field.key === 'matricCertification'
                                        ? matricProgramOptions
                                        : field.key === 'interCertification'
                                            ? intermediateProgramOptions
                                            : field.key === 'ugDegreeAwardingInstitute'
                                                ? degreeAwardingOptions
                                                : undefined
                                const mailingFieldLocked = step.id === 'mailing' && draft.mailingLocked === 'true'
                                const pakistaniNationalityLocked = membership === 'Computing Graduate' && step.id === 'personal' && field.key === 'nationality' && draft.applicantType === 'Pakistani'
                                const maxFileSize = membership === 'Computing Graduate' && (
                                    (step.id === 'documents' && ['docPhoto', 'docCnicFront', 'docCnicBack'].includes(field.key)) ||
                                    (step.id === 'matric' && ['matricMarksheet', 'matricCertificate'].includes(field.key)) ||
                                    (step.id === 'intermediate' && ['interMarksheet', 'interCertificate'].includes(field.key)) ||
                                    (step.id === 'undergrad' && ['ugTranscript1', 'ugTranscript2', 'ugDegree'].includes(field.key))
                                ) ? 500 * 1024 : undefined
                                const graduateLocked = step.id === 'undergrad' && membership === 'Computing Graduate' && (isLoadingGraduate || draft.ugLocked === 'true')
                                return <WizardField key={field.key} field={field} draft={draft} locked={locked || graduateLocked || pakistaniNationalityLocked || mailingFieldLocked || (step.id === 'permanent' && draft.domicileLocked === 'true')} options={field.key === 'empCompanyId' ? companyOptions : mailingOptions ?? educationOptions} maxFileSize={maxFileSize} onChange={(value) => field.key === 'mailingProvince' && step.id === 'mailing' ? setMailingProvince(value) : field.key === 'permanentProvince' ? setDomicileProvince(value) : set(field.key, value)} />
                            })}
                        </div>
                    )
                ) : null}

                {step.id === 'review' && membership === 'Computing Graduate' && <ReviewStepContent />}

                {isLoadingBasicInfo && <p className="wizard-save-note" role="status">Loading saved personal information…</p>}
                {isLoadingMailingInfo && <p className="wizard-save-note" role="status">Loading saved mailing information…</p>}
                {isLoadingDomicile && <p className="wizard-save-note" role="status">Loading saved domicile address…</p>}
                {isLoadingDocuments && <p className="wizard-save-note" role="status">Loading saved identity documents…</p>}
                {isLoadingEducation && <p className="wizard-save-note" role="status">Loading saved education information…</p>}
                {isLoadingEmployment && <p className="wizard-save-note" role="status">Loading saved employment information…</p>}
                {isLoadingGraduate && <p className="wizard-save-note" role="status">Loading saved Bachelor information…</p>}
                {draft.ugLocked === 'true' && step.id === 'undergrad' && <p className="wizard-save-note" role="status">Your graduate qualification is locked and cannot be changed.</p>}
                {isLoadingMailingOptions && <p className="wizard-save-note" role="status">Loading districts and cities…</p>}
                {draft.mailingLocked === 'true' && step.id === 'mailing' && <p className="wizard-save-note" role="status">Your personal information is locked; mailing details cannot be changed.</p>}
                {formError && <p className="wizard-error" role="alert">{formError}</p>}

                {step.id === 'review' && membership === 'Computing Graduate' && missingCgSteps.length > 0 && (
                    <p className="wizard-error" role="alert">Complete these steps before submitting: {missingCgSteps.join(', ')}.</p>
                )}

                {step.id === 'review' && (
                    <label className="wizard-check wizard-declaration">
                        <input type="checkbox" required={membership !== 'Computing Graduate'} checked={declared} onChange={(event) => setDeclared(event.target.checked)} />
                        <span>I declare that the information provided is true and correct to the best of my knowledge, and I understand that false information may lead to rejection.</span>
                    </label>
                )}

                <div className="wizard-actions">
                    {index === 0 ? <button type="button" className="button-secondary" onClick={onCancel}>Cancel</button> : <button type="button" className="button-secondary" onClick={() => goTo(index - 1)}><ArrowLeft size={15} /> Back</button>}
                    {step.id === 'review' && membership === 'Computing Graduate' && isCgApplicationSubmitted
                        ? <span className="wizard-save-note" role="status">Your Computing Graduate application has already been submitted.</span>
                        : <span className="wizard-save-note"><ShieldCheck size={14} /> Draft kept in this preview session</span>}
                    {step.id === 'review' && membership === 'Computing Graduate' && isCgApplicationSubmitted
                        ? null
                        : <button type="submit" className="button-primary" disabled={isSaving || isLoadingProgress || isLoadingBasicInfo || isLoadingMailingInfo || isLoadingMailingOptions || isLoadingDomicile || isLoadingDocuments || isLoadingEducation || isLoadingEmployment || isLoadingGraduate || isLoadingReview || (step.id === 'review' && membership === 'Computing Graduate' && missingCgSteps.length > 0)}>{isLoadingProgress || isLoadingBasicInfo || isLoadingMailingInfo || isLoadingMailingOptions || isLoadingDomicile || isLoadingDocuments || isLoadingEducation || isLoadingEmployment || isLoadingGraduate || isLoadingReview ? 'Loading…' : isSaving ? 'Saving…' : step.id === 'review' ? <>Submit application <Check size={15} /></> : <>Save & continue <ArrowRight size={15} /></>}</button>}
                </div>
            </form>
            </div>

            <SubmissionTypeDialog
                isOpen={showSubmissionTypeDialog}
                isSubmitting={isSubmittingApplication}
                error={showSubmissionTypeDialog ? formError : undefined}
                onCancel={() => {
                    setShowSubmissionTypeDialog(false)
                    setIsSubmittingApplication(false)
                }}
                onSelect={handleMembershipTypeSelect}
            />

            <CpEligibilityDialog
                isOpen={showCpEligibilityDialog}
                isLoading={isSubmittingApplication}
                error={showCpEligibilityDialog ? formError : undefined}
                onClose={() => setShowCpEligibilityDialog(false)}
                onApplyForCp={handleApplyForCp}
                onContinueWithCg={handleContinueWithCg}
            />
        </>
    )
}

function WizardField({ field, draft, locked = false, options, maxFileSize, onChange }: { field: FieldDef; draft: Draft; locked?: boolean; options?: AddressOption[]; maxFileSize?: number; onChange: (value: string) => void }) {
    const [fileError, setFileError] = useState('')
    const id = `field-${field.key}`
    const rawValue = draft[field.key] ?? ''
    const value = field.type === 'date' && rawValue.startsWith('0001-01-01') ? '' : rawValue
    const required = !field.optional && !field.compute
    const selectOptions = options ?? field.options?.map((option) => ({ id: option, name: option }))
    const label = <span>{field.label}{field.optional && <em> (optional)</em>}</span>
    const className = `form-field wizard-field ${field.wide ? 'wide' : ''}`

    if (field.compute) {
        return (
            <label className={className} htmlFor={id}>
                {label}
                <input id={id} readOnly className="computed-input" value={field.compute(draft)} placeholder="Calculated automatically" />
            </label>
        )
    }

    if (field.type === 'file') {
        return (
            <div className={className}>
                <label htmlFor={id}>{label}</label>
                <label className={`upload-box ${value ? 'has-file' : ''}`} htmlFor={id}>
                    {value.startsWith('data:image/')
                        ? <img src={value} alt={`${field.label} preview`} style={{ maxWidth: 72, maxHeight: 48, objectFit: 'cover' }} />
                        : <FileUp size={17} />}
                    <span>{value.startsWith('data:image/') ? 'Image selected' : value || 'Choose a file'}</span>
                    <small>{value ? 'Replace' : 'Browse'}</small>
                </label>
                {maxFileSize && <small>Maximum size: 500 KB</small>}
                <input
                    id={id}
                    className="upload-input"
                    type="file"
                    accept={maxFileSize ? '.jpg,.jpeg,.png,image/jpeg,image/png' : '.pdf,.jpg,.jpeg,.png'}
                    disabled={locked}
                    required={required && !locked && !value}
                    onChange={(event) => {
                        const file = event.target.files?.[0]
                        if (!file) return
                        if (maxFileSize && file.size > maxFileSize) {
                            setFileError('File must be 500 KB or smaller.')
                            event.target.value = ''
                            return
                        }
                        const extension = file.name.split('.').pop()?.toLowerCase()
                        if (maxFileSize && (!['jpg', 'jpeg', 'png'].includes(extension ?? '') || (file.type && !['image/jpeg', 'image/png'].includes(file.type)))) {
                            setFileError('Files must be JPG or PNG images.')
                            event.target.value = ''
                            return
                        }
                        setFileError('')
                        if (!maxFileSize) {
                            onChange(file.name)
                            return
                        }
                        const reader = new FileReader()
                        reader.onload = () => {
                            if (typeof reader.result === 'string') onChange(reader.result)
                            else setFileError('Unable to read the selected image.')
                        }
                        reader.onerror = () => setFileError('Unable to read the selected image.')
                        reader.readAsDataURL(file)
                    }}
                />
                {fileError && <small className="wizard-error" role="alert">{fileError}</small>}
            </div>
        )
    }

    return (
        <label className={className} htmlFor={id}>
            {label}
            {field.type === 'select' ? (
                <select id={id} required={required && !locked && !field.readOnly} disabled={locked || field.readOnly} value={value} onChange={(event) => onChange(event.target.value)}>
                    <option value="" disabled>Select…</option>
                    {selectOptions?.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                </select>
            ) : field.type === 'textarea' ? (
                <textarea id={id} rows={3} required={required && !locked} disabled={locked} placeholder={field.placeholder} value={value} onChange={(event) => onChange(event.target.value)} />
            ) : (
                <input id={id} type={field.type ?? 'text'} min={field.min ?? (field.type === 'number' ? 0 : undefined)} step={field.step} required={required && !locked} readOnly={locked || field.readOnly} placeholder={field.placeholder} value={value} onChange={(event) => onChange(event.target.value)} />
            )}
        </label>
    )
}

function ReviewSummary({ draft, membership, steps, onEdit, readOnly = false, savedCgAccreditation }: { draft: Draft; membership: string; steps: SubStep[]; onEdit?: (index: number) => void; readOnly?: boolean; savedCgAccreditation: boolean | null }) {
    return (
        <div className="review-sections">
            {steps.slice(0, -1).map((step, stepIndex) => (
                <section key={step.id} className="review-section">
                    <div className="review-section-head">
                        <div><span>{step.group}</span><h3>{step.title}</h3></div>
                        {!readOnly && onEdit && <button type="button" className="text-button" onClick={() => onEdit(stepIndex)}><PencilLine size={14} /> Edit</button>}
                    </div>
                    <dl>
                        {step.id === 'permanent' && draft.permanentSame === 'yes' && <div className="wide"><dt>Domicile Address</dt><dd>Same as mailing address</dd></div>}
                        {step.id === 'personal' && membership === 'Computing Graduate' && <div className="wide"><dt>University accredited by NCEAC</dt><dd>{savedCgAccreditation ?? draft.nceacAccredited === 'yes' ? 'Yes' : 'No'}</dd></div>}
                        {step.id === 'experience' && membership === 'Computing Graduate' && <div className="wide"><dt>Currently employed</dt><dd>{draft.employed === 'yes' ? 'Yes' : draft.employed === 'no' ? 'No' : '—'}</dd></div>}
                        {visibleFields(step, draft, membership).filter((field) => !readOnly || displayValue(field, draft) !== '—').map((field) => <div key={field.key} className={field.wide ? 'wide' : undefined}><dt>{field.label}</dt><dd>{displayValue(field, draft)}</dd></div>)}
                    </dl>
                </section>
            ))}
        </div>
    )
}