import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ArrowLeft, ArrowRight, Check, FileUp, PencilLine, ShieldCheck } from 'lucide-react'
import {
    getDomicileInformation,
    getMailingCities,
    getMailingDistricts,
    getMailingInformation,
    getMailingProvinces,
    saveDomicileInformation,
} from './api'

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
    min?: number
    when?: (draft: Draft) => boolean
    compute?: (draft: Draft) => string
    step?: string
}

type SubStep = { id: string; group: string; title: string; description: string; fields: FieldDef[] }

const associateExperienceMinimumYears = 2

const provinces = ['Punjab', 'Sindh', 'Khyber Pakhtunkhwa', 'Balochistan', 'Islamabad Capital Territory', 'Gilgit-Baltistan', 'Azad Jammu & Kashmir']

const percentage = (obtainedKey: string, totalKey: string) => (draft: Draft) => {
    const obtained = Number(draft[obtainedKey])
    const total = Number(draft[totalKey])
    if (!draft[obtainedKey] || !total || obtained < 0 || obtained > total) return ''
    return `${((obtained / total) * 100).toFixed(2)}%`
}

const addressFields = (prefix: string): FieldDef[] => [
    { key: `${prefix}Province`, label: 'Province', type: 'select' },
    { key: `${prefix}District`, label: 'District', type: 'select' },
    { key: `${prefix}City`, label: 'City', type: 'select' },
    { key: `${prefix}Address`, label: 'Complete address', type: 'textarea', placeholder: 'House no., street, area, sector', wide: true },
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
            { key: 'domicileProvince', label: 'Domicile province', type: 'select', options: provinces },
            { key: 'domicileDistrict', label: 'Domicile district' },
            { key: 'domicileCity', label: 'Domicile city' },
        ],
    },
    { id: 'mailing', group: 'Personal info', title: 'Mailing address', description: 'Where your membership card and correspondence will be sent.', fields: mailingFields },
    { id: 'permanent', group: 'Personal info', title: 'Permanent address', description: 'Your permanent residential address.', fields: addressFields('permanent') },
    {
        id: 'documents', group: 'Personal info', title: 'Identity documents', description: 'Upload clear scans or photos. Accepted formats: PDF, JPG or PNG.',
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
            { key: 'matricCertification', label: 'Certification', type: 'select', options: ['Matric', 'O-Level'] },
            { key: 'matricBoard', label: 'Board', placeholder: 'e.g. BISE Lahore' },
            { key: 'matricYear', label: 'Passing year', type: 'number', placeholder: 'YYYY' },
            { key: 'matricObtained', label: 'Obtained marks', type: 'number' },
            { key: 'matricTotal', label: 'Total marks', type: 'number' },
            { key: 'matricPercentage', label: 'Percentage', compute: percentage('matricObtained', 'matricTotal') },
            { key: 'matricCertificate', label: 'Certificate', type: 'file', wide: true },
        ],
    },
    {
        id: 'intermediate', group: 'Education', title: 'Intermediate / A-Level', description: 'Higher secondary qualification.',
        fields: [
            { key: 'interCertification', label: 'Certification', type: 'select', options: ['Intermediate (FSc / ICS)', 'A-Level', 'DAE'] },
            { key: 'interBoard', label: 'Board', placeholder: 'e.g. BISE Lahore' },
            { key: 'interPart1Year', label: '1st year passing year', type: 'number', placeholder: 'YYYY' },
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

const employedFields: FieldDef[] = [
    { key: 'empEmployer', label: 'Employer name', wide: true },
    { key: 'empYears', label: 'Experience (years)', type: 'number', step: '0.5' },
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
        return draft.employed === 'yes' ? employedFields : draft.employed === 'no' ? unemployedFields : []
    }
    if (step.id === 'undergrad' && membership === 'Computing Associate') {
        return step.fields.map((field) => ({ ...field, optional: true }))
    }
    return step.fields.filter((field) => !field.when || field.when(draft))
}

const displayValue = (field: FieldDef, draft: Draft) => (field.compute ? field.compute(draft) : draft[field.key]) || '—'

export function MembershipApplication({ membership, draft, readOnly = false, onChange, onCancel, onSubmit, onLoadBasicInfo, onSaveBasicInfo, onLoadMailingInfo, onLoadMailingOptions, onSaveMailingInfo }: { membership: string; draft: Draft; readOnly?: boolean; onChange: (draft: Draft) => void; onCancel: () => void; onSubmit: () => void; onLoadBasicInfo: () => Promise<Draft>; onSaveBasicInfo: (draft: Draft) => Promise<void>; onLoadMailingInfo: () => Promise<MailingInfoLoad>; onLoadMailingOptions: (provinceId: string) => Promise<MailingLocationOptions>; onSaveMailingInfo: (draft: Draft) => Promise<void> }) {
    const [index, setIndex] = useState(0)
    const [completed, setCompleted] = useState<Set<string>>(new Set())
    const [declared, setDeclared] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [isLoadingBasicInfo, setIsLoadingBasicInfo] = useState(false)
    const [isLoadingMailingInfo, setIsLoadingMailingInfo] = useState(false)
    const [isLoadingMailingOptions, setIsLoadingMailingOptions] = useState(false)
    const [mailingProvinceOptions, setMailingProvinceOptions] = useState<AddressOption[]>([])
    const [mailingDistrictOptions, setMailingDistrictOptions] = useState<AddressOption[]>([])
    const [mailingCityOptions, setMailingCityOptions] = useState<AddressOption[]>([])
    const [formError, setFormError] = useState('')
    const [isLoadingDomicile, setIsLoadingDomicile] = useState(false)
    const [domicileProvinceOptions, setDomicileProvinceOptions] = useState<AddressOption[]>([])
    const [domicileDistrictOptions, setDomicileDistrictOptions] = useState<AddressOption[]>([])
    const [domicileCityOptions, setDomicileCityOptions] = useState<AddressOption[]>([])
    const domicileOptionRequestRef = useRef(0)
    const headingRef = useRef<HTMLHeadingElement>(null)
    const draftRef = useRef(draft)
    const onChangeRef = useRef(onChange)
    const mailingOptionRequestRef = useRef(0)
    draftRef.current = draft
    onChangeRef.current = onChange
    const steps = applicationSteps(membership)
    const step = steps[index]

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
                if (active) setFormError(error instanceof Error ? error.message : 'Unable to load permanent address.')
            })
            .finally(() => {
                if (active) setIsLoadingDomicile(false)
            })

        return () => { active = false }
    }, [membership, step.id])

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
        if (draft.applicantType === 'Foreigner') throw new Error('Foreigner permanent addresses are not supported yet.')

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

    const set = (key: string, value: string) => onChange({ ...draft, [key]: value })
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
        if (isLoadingBasicInfo || isLoadingMailingInfo || isLoadingMailingOptions || isLoadingDomicile) return
        if (step.id === 'review') {
            const error = validateApplication()
            if (error) {
                setFormError(error)
                return
            }
            if (declared) onSubmit()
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
                setFormError(saveError instanceof Error ? saveError.message : 'Unable to save permanent address.')
                return
            } finally {
                setIsSaving(false)
            }
        }
        setCompleted((current) => new Set(current).add(step.id))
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
                <ReviewSummary draft={draft} membership={membership} steps={steps} readOnly />
                <div className="wizard-actions">
                    <span className="wizard-save-note"><ShieldCheck size={14} /> Submitted application · View only</span>
                    <button type="button" className="button-secondary" onClick={onCancel}><ArrowLeft size={15} /> Back to overview</button>
                </div>
            </section>
        )
    }

    return (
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
                                <button type="button" className="wizard-group-title" onClick={() => goTo(items[0].itemIndex)} aria-current={groupActive && !showChildren ? 'step' : undefined}>
                                    <span className="wizard-dot">{groupDone ? <Check size={12} /> : groupIndex + 1}</span>{group}
                                </button>
                                {showChildren && (
                                    <ul>
                                        {items.map(({ item, itemIndex }) => (
                                            <li key={item.id}>
                                                <button type="button" className={`wizard-sub ${itemIndex === index ? 'current' : ''} ${completed.has(item.id) ? 'done' : ''}`} onClick={() => goTo(itemIndex)} aria-current={itemIndex === index ? 'step' : undefined}>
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
                        <span>My permanent address is the same as my mailing address</span>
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

                {step.id === 'review' ? (
                    <ReviewSummary draft={draft} membership={membership} steps={steps} onEdit={goTo} />
                ) : (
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
                                const mailingFieldLocked = step.id === 'mailing' && draft.mailingLocked === 'true'
                                return <WizardField key={field.key} field={field} draft={draft} locked={locked || mailingFieldLocked || (step.id === 'permanent' && draft.domicileLocked === 'true')} options={mailingOptions} onChange={(value) => field.key === 'mailingProvince' && step.id === 'mailing' ? setMailingProvince(value) : field.key === 'permanentProvince' ? setDomicileProvince(value) : set(field.key, value)} />
                            })}
                        </div>
                    )
                )}

                {isLoadingBasicInfo && <p className="wizard-save-note" role="status">Loading saved personal information…</p>}
                {isLoadingMailingInfo && <p className="wizard-save-note" role="status">Loading saved mailing information…</p>}
                {isLoadingDomicile && <p className="wizard-save-note" role="status">Loading saved permanent address…</p>}
                {isLoadingMailingOptions && <p className="wizard-save-note" role="status">Loading districts and cities…</p>}
                {draft.mailingLocked === 'true' && step.id === 'mailing' && <p className="wizard-save-note" role="status">Your personal information is locked; mailing details cannot be changed.</p>}
                {formError && <p className="wizard-error" role="alert">{formError}</p>}

                {step.id === 'review' && (
                    <label className="wizard-check wizard-declaration">
                        <input type="checkbox" required checked={declared} onChange={(event) => setDeclared(event.target.checked)} />
                        <span>I declare that the information provided is true and correct to the best of my knowledge, and I understand that false information may lead to rejection.</span>
                    </label>
                )}

                <div className="wizard-actions">
                    {index === 0 ? <button type="button" className="button-secondary" onClick={onCancel}>Cancel</button> : <button type="button" className="button-secondary" onClick={() => goTo(index - 1)}><ArrowLeft size={15} /> Back</button>}
                    <span className="wizard-save-note"><ShieldCheck size={14} /> Draft kept in this preview session</span>
                    <button type="submit" className="button-primary" disabled={isSaving || isLoadingBasicInfo || isLoadingMailingInfo || isLoadingMailingOptions || isLoadingDomicile}>{isLoadingBasicInfo || isLoadingMailingInfo || isLoadingMailingOptions || isLoadingDomicile ? 'Loading…' : isSaving ? 'Saving…' : step.id === 'review' ? <>Submit application <Check size={15} /></> : <>Save & continue <ArrowRight size={15} /></>}</button>
                </div>
            </form>
        </div>
    )
}

function WizardField({ field, draft, locked = false, options, onChange }: { field: FieldDef; draft: Draft; locked?: boolean; options?: AddressOption[]; onChange: (value: string) => void }) {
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
                    <FileUp size={17} />
                    <span>{value || 'Choose a file'}</span>
                    <small>{value ? 'Replace' : 'Browse'}</small>
                </label>
                <input id={id} className="upload-input" type="file" accept=".pdf,.jpg,.jpeg,.png" required={required && !value} onChange={(event) => onChange(event.target.files?.[0]?.name ?? value)} />
            </div>
        )
    }

    return (
        <label className={className} htmlFor={id}>
            {label}
            {field.type === 'select' ? (
                <select id={id} required={required} disabled={locked} value={value} onChange={(event) => onChange(event.target.value)}>
                    <option value="" disabled>Select…</option>
                    {selectOptions?.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                </select>
            ) : field.type === 'textarea' ? (
                <textarea id={id} rows={3} required={required} disabled={locked} placeholder={field.placeholder} value={value} onChange={(event) => onChange(event.target.value)} />
            ) : (
                <input id={id} type={field.type ?? 'text'} min={field.min ?? (field.type === 'number' ? 0 : undefined)} step={field.step} required={required} readOnly={locked} placeholder={field.placeholder} value={value} onChange={(event) => onChange(event.target.value)} />
            )}
        </label>
    )
}

function ReviewSummary({ draft, membership, steps, onEdit, readOnly = false }: { draft: Draft; membership: string; steps: SubStep[]; onEdit?: (index: number) => void; readOnly?: boolean }) {
    return (
        <div className="review-sections">
            {steps.slice(0, -1).map((step, stepIndex) => (
                <section key={step.id} className="review-section">
                    <div className="review-section-head">
                        <div><span>{step.group}</span><h3>{step.title}</h3></div>
                        {!readOnly && onEdit && <button type="button" className="text-button" onClick={() => onEdit(stepIndex)}><PencilLine size={14} /> Edit</button>}
                    </div>
                    <dl>
                        {step.id === 'permanent' && draft.permanentSame === 'yes' && <div className="wide"><dt>Permanent address</dt><dd>Same as mailing address</dd></div>}
                        {step.id === 'personal' && membership === 'Computing Graduate' && <div className="wide"><dt>University accredited by NCEAC</dt><dd>{draft.nceacAccredited === 'yes' ? 'Yes' : 'No'}</dd></div>}
                        {step.id === 'experience' && membership === 'Computing Graduate' && <div className="wide"><dt>Currently employed</dt><dd>{draft.employed === 'yes' ? 'Yes' : draft.employed === 'no' ? 'No' : '—'}</dd></div>}
                        {visibleFields(step, draft, membership).filter((field) => !readOnly || displayValue(field, draft) !== '—').map((field) => <div key={field.key} className={field.wide ? 'wide' : undefined}><dt>{field.label}</dt><dd>{displayValue(field, draft)}</dd></div>)}
                    </dl>
                </section>
            ))}
        </div>
    )
}