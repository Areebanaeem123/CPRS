'use client'

import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react'
import { MembershipApplication, type Draft } from './MembershipApplication'
import { EligibilityDialog } from './EligibilityDialog'
import { applyForCG, forgotPassword, getBasicInformation as getBasicInformationApi, getCgApplicationCardState, getCgApplicationExists, getCgFeeChallan, getCgPaidChallanBankOptions, getCgOverviewTimeline, getMailingCities, getMailingDistricts, getMailingInformation as getMailingInformationApi, getMailingProvinces, getCurrentUser, login, logout, register, resetPassword, saveBasicInformation as saveBasicInformationApi, saveMailingInformation as saveMailingInformationApi, submitCgPaidChallan, type AddressLookupOption, type AuthUser, type BasicInfoPayload, type CgApplicationCardState, type CgFeeChallan as CgFeeChallanData, type CgOverviewTimeline as CgOverviewTimelineData, type CgPaidChallanBankOption, type MailingInfoPayload } from './api'
import {
  ArrowLeft,
  ArrowRight,
  ArrowUpRight,
  Check,
  CheckCircle2,
  Download,
  ChevronDown,
  ChevronRight,
  CircleHelp,
  Clock3,
  FileText,
  GraduationCap,
  Globe,
  Eye,
  EyeOff,
  Home,
  Link2,
  LogOut,
  Mail,
  MapPin,
  Menu,
  Phone,
  Plus,
  Search,
  ShieldCheck,
  UserRound,
  UsersRound,
  X,
} from 'lucide-react'

type Section = 'Overview' | 'My application' | 'My profile' | 'Help & support'

type Membership = 'Computing Graduate' | 'Computing Professional' | 'Computing Fellow' | 'Computing Associate'
type Application = { id: string; membership: Membership; draft?: Draft }
type SignedInUser = { name: string; email: string; phoneNumber: string }

const initialsOf = (name: string) => name.trim().split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]?.toUpperCase() ?? '').join('') || 'U'
const errorMessage = (error: unknown) => error instanceof Error ? error.message : 'Something went wrong. Please try again.'

const navItems: { label: Section; icon: typeof Home }[] = [
  { label: 'Overview', icon: Home },
  { label: 'My application', icon: FileText },
]

const membershipOptions: { name: Membership; short: string; description: string }[] = [
  { name: 'Computing Graduate', short: 'CG', description: 'For graduates of an accredited computing programme.' },
  { name: 'Computing Professional', short: 'CP', description: 'For experienced computing professionals.' },
  { name: 'Computing Fellow', short: 'CF', description: 'For senior leaders and contributors in computing.' },
  { name: 'Computing Associate', short: 'CA', description: 'For computing associates and industry contributors.' },
]

const cgOverviewTimelineStages = [
  { id: 1, name: 'Account Activation' },
  { id: 2, name: 'Email Verification' },
  { id: 3, name: 'Application Submission' },
  { id: 4, name: 'Application Verification' },
  { id: 5, name: 'Fee Challan Submission' },
  { id: 6, name: 'Fee Verification' },
  { id: 7, name: 'NCEAC No Allotment' },
]

type CgTimelineState = 'complete' | 'pending' | 'rejected' | 'disabled'

const cgTimelineStageState = (stageId: number, timeline: CgOverviewTimelineData): CgTimelineState => {
  const applicationStatus = timeline.applicationStatus ?? 0
  let completedThrough = Math.max(0, Math.min(7, applicationStatus))
  let rejectedStage = 0

  if (timeline.verificationStatus === 3) {
    completedThrough = 3
    rejectedStage = 4
  } else if (applicationStatus === 4) {
    if (timeline.verificationStatus === 1) {
      completedThrough = 4
    } else {
      completedThrough = 3
    }
  } else if (applicationStatus === 3 && timeline.verificationStatus === 1) {
    completedThrough = 4
  }

  if (stageId <= completedThrough) return 'complete'
  if (stageId === rejectedStage) return 'rejected'
  if (rejectedStage === 0 && stageId === completedThrough + 1 && stageId <= 7) return 'pending'
  return 'disabled'
}

const formatCnic = (value: string) => {
  const digits = value.replace(/\D/g, '').slice(0, 13)
  if (digits.length > 12) return `${digits.slice(0, 5)}-${digits.slice(5, 12)}-${digits.slice(12)}`
  if (digits.length > 5) return `${digits.slice(0, 5)}-${digits.slice(5)}`
  return digits
}

const nationalities = [
  'Afghan',
  'Albanian',
  'Algerian',
  'American',
  'Andorran',
  'Angolan',
  'Antiguan/Barbudan',
  'Argentine',
  'Armenian',
  'Australian',
  'Austrian',
  'Azerbaijani',
  'Bahamian',
  'Bahraini',
  'Bangladeshi',
  'Barbadian',
  'Belarusian',
  'Belgian',
  'Belizean',
  'Beninese',
  'Bhutanese',
  'Bolivian',
  'Bosnian/Herzegovinian',
  'Botswanan',
  'Brazilian',
  'British',
  'Bruneian',
  'Bulgarian',
  'Burkinabé',
  'Burmese',
  'Burundian',
  'Cambodian',
  'Cameroonian',
  'Canadian',
  'Cape Verdean',
  'Central African',
  'Chadian',
  'Chilean',
  'Chinese',
  'Colombian',
  'Comoran',
  'Congolese (DR Congo)',
  'Congolese (Republic of the Congo)',
  'Costa Rican',
  'Croatian',
  'Cuban',
  'Cypriot',
  'Czech',
  'Danish',
  'Djiboutian',
  'Dominican (Dominica)',
  'Dominican (Dominican Republic)',
  'Dutch',
  'Ecuadorian',
  'Egyptian',
  'Emirati',
  'Equatorial Guinean',
  'Eritrean',
  'Estonian',
  'Eswatini (Swazi)',
  'Ethiopian',
  'Fijian',
  'Filipino',
  'Finnish',
  'French',
  'Gabonese',
  'Gambian',
  'Georgian',
  'German',
  'Ghanaian',
  'Greek',
  'Grenadian',
  'Guatemalan',
  'Guinean',
  'Guinea-Bissauan',
  'Guyanese',
  'Haitian',
  'Honduran',
  'Hungarian',
  'Icelandic',
  'Indian',
  'Indonesian',
  'Iranian',
  'Iraqi',
  'Irish',
  'Israeli',
  'Italian',
  'Ivorian',
  'Jamaican',
  'Japanese',
  'Jordanian',
  'Kazakh',
  'Kenyan',
  'Kittitian/Nevisian',
  'Kiribati (I-Kiribati)',
  'Kosovar',
  'Kuwaiti',
  'Kyrgyz',
  'Lao',
  'Latvian',
  'Lebanese',
  'Liberian',
  'Libyan',
  'Liechtensteiner',
  'Lithuanian',
  'Luxembourgish',
  'Malagasy',
  'Malawian',
  'Malaysian',
  'Maldivian',
  'Malian',
  'Maltese',
  'Marshallese',
  'Mauritanian',
  'Mauritian',
  'Mexican',
  'Micronesian',
  'Moldovan',
  'Monégasque',
  'Mongolian',
  'Montenegrin',
  'Moroccan',
  'Mosotho (Lesotho)',
  'Mozambican',
  'Namibian',
  'Nauruan',
  'Nepalese',
  'New Zealander',
  'Nicaraguan',
  'Nigerian',
  'Nigerien',
  'North Korean',
  'North Macedonian',
  'Norwegian',
  'Omani',
  'Pakistani',
  'Palauan',
  'Palestinian',
  'Panamanian',
  'Papua New Guinean',
  'Paraguayan',
  'Peruvian',
  'Polish',
  'Portuguese',
  'Qatari',
  'Romanian',
  'Russian',
  'Rwandan',
  'Saint Lucian',
  'Salvadoran',
  'Samoan',
  'San Marinese',
  'São Toméan',
  'Saudi',
  'Senegalese',
  'Serbian',
  'Seychellois',
  'Sierra Leonean',
  'Singaporean',
  'Slovak',
  'Slovenian',
  'Solomon Islander',
  'Somali',
  'South African',
  'South Korean',
  'South Sudanese',
  'Spanish',
  'Sri Lankan',
  'Sudanese',
  'Surinamese',
  'Swedish',
  'Swiss',
  'Syrian',
  'Taiwanese',
  'Tajik',
  'Tanzanian',
  'Thai',
  'Timorese',
  'Togolese',
  'Tongan',
  'Trinidadian/Tobagonian',
  'Tunisian',
  'Turkish',
  'Turkmen',
  'Tuvaluan',
  'Ugandan',
  'Ukrainian',
  'Uruguayan',
  'Uzbek',
  'Vanuatuan',
  'Vatican',
  'Venezuelan',
  'Vietnamese',
  'Vincentian',
  'Yemeni',
  'Zambian',
  'Zimbabwean',
]

function App() {
  const [section, setSection] = useState<Section>('Overview')
  const [hasEnteredPortal, setHasEnteredPortal] = useState(false)
  const [authReady, setAuthReady] = useState(false)
  const [currentUser, setCurrentUser] = useState<SignedInUser | null>(null)
  const [entryMode, setEntryMode] = useState<'login' | 'signup'>('login')
  const [applications, setApplications] = useState<Application[]>([])
  const [activeMembership, setActiveMembership] = useState<Membership | null>(null)
  const [activeApplicationId, setActiveApplicationId] = useState<string | null>(null)
  const [drafts, setDrafts] = useState<Partial<Record<Membership, Draft>>>({})
  const [profileData, setProfileData] = useState<Draft>({})
  const [search, setSearch] = useState('')
  const [profileMenuOpen, setProfileMenuOpen] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [notice, setNotice] = useState('')
  const [authMessage, setAuthMessage] = useState('')
  const [authError, setAuthError] = useState('')
  const [resetPasswordToken, setResetPasswordToken] = useState('')
  const [showDraftNotice, setShowDraftNotice] = useState(true)
  const [eligibilityMembership, setEligibilityMembership] = useState<'Computing Graduate' | 'Computing Professional' | 'Computing Associate' | null>(null)
  const [cgCardState, setCgCardState] = useState<CgApplicationCardState | 'loading' | 'error'>('loading')
  const [cgOverviewTimeline, setCgOverviewTimeline] = useState<CgOverviewTimelineData | null>(null)
  const [cgOverviewTimelineError, setCgOverviewTimelineError] = useState('')
  const [cgFeeChallan, setCgFeeChallan] = useState<CgFeeChallanData | null>(null)
  const [cgFeeChallanError, setCgFeeChallanError] = useState('')
  const [paidChallanFile, setPaidChallanFile] = useState<File | null>(null)
  const [paidChallanBanks, setPaidChallanBanks] = useState<CgPaidChallanBankOption[]>([])
  const [paidChallanBankError, setPaidChallanBankError] = useState('')
  const [paidChallanBankTypeId, setPaidChallanBankTypeId] = useState<number | ''>('')
  const [paidChallanDepositDate, setPaidChallanDepositDate] = useState('')
  const [paidChallanDepositAmount, setPaidChallanDepositAmount] = useState('')
  const [paidChallanBankAddress, setPaidChallanBankAddress] = useState('')
  const [paidChallanError, setPaidChallanError] = useState('')
  const [paidChallanMessage, setPaidChallanMessage] = useState('')
  const [paidChallanSubmitting, setPaidChallanSubmitting] = useState(false)
  const [paidChallanInputKey, setPaidChallanInputKey] = useState(0)
  const [isViewingSubmittedCgApplication, setIsViewingSubmittedCgApplication] = useState(false)
  const [isEditingRejectedCgApplication, setIsEditingRejectedCgApplication] = useState(false)
  const activeApplication = applications.find((application) => application.id === activeApplicationId)

  useEffect(() => {
    const params = new URLSearchParams(window.location.search)
    const confirmation = params.get('emailConfirmation')
    const resetToken = params.get('resetPasswordToken')
    if (confirmation === 'success') {
      setAuthMessage('Your email is confirmed. Sign in to continue.')
    } else if (confirmation === 'failed') {
      setAuthError('We could not confirm that email address. Please request a new confirmation email.')
    }
    if (resetToken) {
      setResetPasswordToken(resetToken)
    }

    if (confirmation || resetToken) {
      window.history.replaceState({}, '', window.location.pathname)
    }
  }, [])

  useEffect(() => {
    let active = true
    getCurrentUser()
      .then((user) => {
        if (!active || !user) return
        setCurrentUser({ name: user.name, email: user.email, phoneNumber: user.phoneNumber })
        setProfileData((current) => ({
          ...current,
          fullName: user.name,
          email: user.email,
          phone: user.phoneNumber || current.phone || '',
        }))
        setHasEnteredPortal(true)
      })
      .catch((error: unknown) => {
        if (active) setAuthError(errorMessage(error))
      })
      .finally(() => {
        if (active) setAuthReady(true)
      })

    return () => {
      active = false
    }
  }, [])

  const filteredMembershipOptions = useMemo(() => {
    const query = search.trim().toLowerCase()
    if (!query) return membershipOptions
    return membershipOptions.filter((item) => item.name.toLowerCase().includes(query))
  }, [search])

  const navigate = (nextSection: Section, allowApplicationEntry = false) => {
    if (nextSection === 'My application' && !activeMembership && !allowApplicationEntry) return
    setSection(nextSection)
    setMobileNavOpen(false)
    setSearch('')
  }

  const handlePaidChallanSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const amount = Number(paidChallanDepositAmount)
    if (!cgFeeChallan?.canUploadPaidChallan || !paidChallanFile || paidChallanBankTypeId === '' ||
      !paidChallanDepositDate || !Number.isInteger(amount) || amount <= 0 || paidChallanSubmitting) return

    setPaidChallanSubmitting(true)
    setPaidChallanError('')
    setPaidChallanMessage('')
    try {
      const result = await submitCgPaidChallan(
        paidChallanFile,
        paidChallanBankTypeId,
        paidChallanDepositDate,
        amount,
        paidChallanBankAddress,
      )
      setPaidChallanMessage(result.message)
      setPaidChallanFile(null)
      setPaidChallanInputKey((key) => key + 1)
      setCgFeeChallan((current) => current ? { ...current, canUploadPaidChallan: false, feeVerificationStatus: 2 } : current)
      try {
        setCgFeeChallan(await getCgFeeChallan())
      } catch (refreshError) {
        setCgFeeChallanError(errorMessage(refreshError))
      }
    } catch (error) {
      setPaidChallanError(errorMessage(error))
    } finally {
      setPaidChallanSubmitting(false)
    }
  }

  useEffect(() => {
    if (!hasEnteredPortal || section !== 'Overview') return
    let active = true
    setCgOverviewTimeline(null)
    setCgOverviewTimelineError('')
    setCgFeeChallan(null)
    setCgFeeChallanError('')
    getCgOverviewTimeline()
      .then(async (timeline) => {
        if (!active) return
        setCgOverviewTimeline(timeline)
        if ((timeline?.applicationStatus !== 4 && timeline?.applicationStatus !== 5) || timeline.verificationStatus !== 1) return
        try {
          const challan = await getCgFeeChallan()
          if (active) {
            setCgFeeChallan(challan)
            setPaidChallanBankTypeId(challan.selectedBankTypeId ?? '')
            setPaidChallanDepositDate(challan.depositDate?.slice(0, 10) ?? '')
            setPaidChallanDepositAmount(challan.depositAmount == null ? '' : String(challan.depositAmount))
            setPaidChallanBankAddress(challan.bankAddress ?? '')
          }
        } catch (error) {
          if (active) setCgFeeChallanError(errorMessage(error))
        }
        try {
          const banks = await getCgPaidChallanBankOptions()
          if (active) {
            setPaidChallanBanks(banks)
            setPaidChallanBankError('')
          }
        } catch (error) {
          if (active) setPaidChallanBankError(errorMessage(error))
        }
      })
      .catch((error: unknown) => {
        if (active) setCgOverviewTimelineError(errorMessage(error))
      })
    return () => { active = false }
  }, [hasEnteredPortal, section])

  useEffect(() => {
    if (!hasEnteredPortal) return
    let active = true
    setCgCardState('loading')
    getCgApplicationCardState()
      .then(({ state }) => {
        if (active) setCgCardState(state)
      })
      .catch((error: unknown) => {
        if (!active) return
        setCgCardState('error')
        setNotice(errorMessage(error))
      })
    return () => { active = false }
  }, [hasEnteredPortal])

  const openSubmittedCgApplication = () => {
    setActiveMembership('Computing Graduate')
    setActiveApplicationId(null)
    setIsViewingSubmittedCgApplication(true)
    setIsEditingRejectedCgApplication(false)
    setNotice('')
    navigate('My application', true)
  }

  const openRejectedCgApplication = async () => {
    try {
      const timeline = await getCgOverviewTimeline()
      setCgOverviewTimeline(timeline)
      setCgOverviewTimelineError('')
    } catch (error) {
      setCgOverviewTimelineError(errorMessage(error))
    }
    setActiveMembership('Computing Graduate')
    setActiveApplicationId(null)
    setIsViewingSubmittedCgApplication(false)
    setIsEditingRejectedCgApplication(true)
    setNotice('')
    navigate('My application', true)
  }

  const handleMembershipApply = async (membership: Membership) => {
    if (membership === 'Computing Graduate') {
      try {
        setCgCardState('loading')
        const { state } = await getCgApplicationCardState()
        setCgCardState(state)
        if (state === 'submitted') {
          openSubmittedCgApplication()
          return
        }
        if (state === 'rejected') {
          await openRejectedCgApplication()
          return
        }
        if (state === 'started') {
          applyFor(membership)
          return
        }
        if (state === 'notApplied') {
          setEligibilityMembership(membership)
          return
        }
        if (applications.some((application) => application.membership === membership && application.draft)) {
          applyFor(membership)
          return
        }
        const { exists } = await getCgApplicationExists()
        if (exists) {
          applyFor(membership)
          return
        }
      } catch (error) {
        setCgCardState('error')
        setNotice(errorMessage(error))
        return
      }
    } else if (applications.some((application) => application.membership === membership && application.draft)) {
      applyFor(membership)
      return
    }

    if (membership === 'Computing Graduate' || membership === 'Computing Professional' || membership === 'Computing Associate') {
      setEligibilityMembership(membership)
      return
    }

    applyFor(membership)
  }

  const applyFor = (membership: Membership) => {
    const submittedApplication = applications.find((application) => application.membership === membership && application.draft)
    setIsViewingSubmittedCgApplication(false)
    setIsEditingRejectedCgApplication(false)
    setActiveMembership(membership)
    setActiveApplicationId(submittedApplication?.id ?? null)
    if (!submittedApplication) {
      setDrafts((current) => ({
        ...current,
        [membership]: {
          fullName: profileData.fullName ?? '',
          fatherName: profileData.fatherName ?? profileData.fatherOrSpouseName ?? '',
          applicantType: profileData.passport ? 'Foreigner' : profileData.cnic ? 'Pakistani' : '',
          cnic: profileData.cnic ?? '',
          passport: profileData.passport ?? '',
          dob: profileData.dob?.startsWith('0001-01-01') ? '' : profileData.dob ?? '',
          phone: profileData.phone ?? '',
          email: profileData.email ?? '',
          nationality: profileData.nationality ?? '',
          ...(current[membership] ?? {}),
        },
      }))
    }
    setNotice('')
    navigate('My application', true)
  }

  const updateApplicationDraft = (membership: Membership, next: Draft) => {
    setDrafts((current) => ({ ...current, [membership]: next }))
    setProfileData((current) => ({ ...current, ...next }))
  }

  const loadCgBasicInformation = useCallback(async (): Promise<Draft> => {
    const saved = await getBasicInformationApi()
    const genderNames: Record<number, string> = { 1: 'Male', 2: 'Female', 3: 'Transgender' }
    const religionNames: Record<number, string> = { 1: 'Islam', 2: 'Hinduism', 3: 'Christianity', 4: 'Other' }
    const dob = saved.dob?.slice(0, 10) ?? ''
    return {
      fullName: saved.applicantName ?? '',
      fatherName: saved.fatherName ?? '',
      motherName: saved.motherName ?? '',
      applicantType: saved.isPakistani === true ? 'Pakistani' : saved.isPakistani === false ? 'Foreigner' : '',
      cnic: saved.cnic ?? '',
      passport: saved.passportNumber ?? '',
      dob: dob.startsWith('0001-01-01') ? '' : dob,
      email: saved.email ?? '',
      nationality: saved.isPakistani === true ? 'Pakistani' : saved.nationalityID ?? '',
      phone: saved.phoneNumber ?? '',
      gender: genderNames[saved.genderID ?? 0] ?? '',
      religion: religionNames[saved.religionID ?? 0] ?? '',
      applicantNameLocked: String(saved.applicantNameLocked),
      cnicLocked: String(saved.cnicLocked),
      passportNumberLocked: String(saved.passportNumberLocked),
      emailLocked: String(saved.emailLocked),
      applicantTypeLocked: String(saved.applicantTypeLocked),
    }
  }, [])

  const saveCgBasicInformation = async (draft: Draft) => {
    const genderIds: Record<string, number> = { Male: 1, Female: 2, Transgender: 3 }
    const religionIds: Record<string, number> = { Islam: 1, Hinduism: 2, Christianity: 3, Other: 4 }
    const payload: BasicInfoPayload = {
      ApplicantName: draft.fullName.trim(),
      FatherName: draft.fatherName.trim(),
      MotherName: draft.motherName.trim(),
      CNIC: draft.applicantType === 'Pakistani' ? draft.cnic.trim() : null,
      PassportNumber: draft.applicantType === 'Foreigner' ? draft.passport.trim() : null,
      DOB: draft.dob,
      Email: draft.email.trim(),
      NationalityID: draft.applicantType === 'Pakistani' ? 'Pakistani' : draft.nationality.trim(),
      PhoneNumber: draft.phone.trim(),
      IsPakistani: draft.applicantType === 'Pakistani' ? true : draft.applicantType === 'Foreigner' ? false : null,
      ReligionID: religionIds[draft.religion] ?? 0,
      GenderID: genderIds[draft.gender] ?? 0,
    }
    await saveBasicInformationApi(payload)
  }

  const loadCgMailingInformation = useCallback(async () => {
    const [saved, provinces] = await Promise.all([
      getMailingInformationApi(),
      getMailingProvinces(),
    ])
    const [districts, cities]: [AddressLookupOption[], AddressLookupOption[]] = saved.provinceID > 0
      ? await Promise.all([getMailingDistricts(saved.provinceID), getMailingCities(saved.provinceID)])
      : [[], []]

    return {
      draft: {
        mailingAddress: saved.address ?? '',
        mailingProvince: saved.provinceID ? String(saved.provinceID) : '',
        mailingDistrict: saved.districtID ? String(saved.districtID) : '',
        mailingCity: saved.cityID ? String(saved.cityID) : '',
        mailingCountryID: String(saved.countryID),
        mailingLocked: String(saved.isLocked),
      },
      provinces,
      districts,
      cities,
    }
  }, [])

  const loadCgMailingOptions = useCallback(async (provinceId: string) => {
    const id = Number(provinceId)
    if (!Number.isInteger(id) || id <= 0) return { districts: [], cities: [] }
    const [districts, cities] = await Promise.all([getMailingDistricts(id), getMailingCities(id)])
    return { districts, cities }
  }, [])

  const saveCgMailingInformation = async (draft: Draft) => {
    const payload: MailingInfoPayload = {
      Address: draft.mailingAddress.trim(),
      CityID: Number(draft.mailingCity),
      DistrictID: Number(draft.mailingDistrict),
      ProvinceID: Number(draft.mailingProvince),
      CountryID: Number(draft.mailingCountryID) || 0,
      IsPakistani: draft.applicantType === 'Pakistani',
    }
    await saveMailingInformationApi(payload)
  }

  const submitApplication = () => {
    if (!activeMembership) return
    setShowDraftNotice(false)
    setIsEditingRejectedCgApplication(false)
    if (activeMembership === 'Computing Graduate') setCgCardState('submitted')
    const id = crypto.randomUUID()
    const submittedDraft = { ...(drafts[activeMembership] ?? {}) }
    setApplications((current) => [{ id, membership: activeMembership, draft: submittedDraft }, ...current])
    setActiveApplicationId(id)
    setSection('Overview')
    setNotice('Your application has been submitted. The council will review it next.')
    window.scrollTo({ top: 0 })
  }

  const logOut = async () => {
    try {
      await logout()
    } catch {
      // Clear the local session state even if the backend is unreachable.
    }
    setHasEnteredPortal(false)
    setCurrentUser(null)
    setEntryMode('login')
    setSection('Overview')
    setActiveMembership(null)
    setActiveApplicationId(null)
    setIsViewingSubmittedCgApplication(false)
    setIsEditingRejectedCgApplication(false)
    setCgCardState('loading')
    setDrafts({})
    setProfileData({})
    setNotice('')
    setSearch('')
    setProfileMenuOpen(false)
  }

  if (!authReady) {
    return <main className="entry-page"><p role="status">Checking your session…</p></main>
  }

  if (!hasEnteredPortal) {
    return <EntryScreen
      mode={entryMode}
      onModeChange={setEntryMode}
      initialMessage={authMessage}
      initialError={authError}
      initialResetToken={resetPasswordToken}
      onAuthenticated={(user) => {
        setCurrentUser({ name: user.name, email: user.email, phoneNumber: user.phoneNumber })
        setProfileData((current) => ({
          ...current,
          fullName: user.name,
          email: user.email,
          phone: user.phoneNumber || current.phone || '',
        }))
        setHasEnteredPortal(true)
      }}
    />
  }

  return (
  <div className="portal-shell">
  {eligibilityMembership && <EligibilityDialog membership={eligibilityMembership} onClose={() => setEligibilityMembership(null)} onAgree={async (details) => {
    if (!eligibilityMembership) return
    const membership = eligibilityMembership
    if (membership === 'Computing Graduate' && details) {
      await applyForCG({
        InstituteID: details.instituteId,
        ProgramCategoryID: details.programCategoryId,
        IntakeBatchYear: details.batchYear,
        IntakeBatchSession: details.sessionId,
        CompletionYear: details.completionYear,
      })
      setProfileData((current) => ({
        ...current,
        nceacAccredited: details.nceacAccredited ? 'yes' : 'no',
        ugInstitute: details.universityName,
        ugProgram: details.programName,
        ugIntakeYear: details.batch,
        ugIntakeSession: details.session,
        ugPassingYear: String(details.completionYear),
      }))
      setDrafts((current) => ({
        ...current,
        [membership]: {
          ...(current[membership] ?? {}),
          nceacAccredited: details.nceacAccredited ? 'yes' : 'no',
          ugInstitute: details.universityName,
          ugProgram: details.programName,
          ugIntakeYear: details.batch,
          ugIntakeSession: details.session,
          ugPassingYear: String(details.completionYear),
        },
      }))
    }
    setEligibilityMembership(null)
    if (membership === 'Computing Graduate') setCgCardState('started')
    applyFor(membership)
  }} />}
      <aside className={`sidebar ${mobileNavOpen ? 'sidebar-open' : ''}`}>
        <a className="brand" href="#overview" onClick={() => navigate('Overview')} aria-label="CPRS home">
          <img className="brand-logo" src="https://hebbkx1anhila5yf.public.blob.vercel-storage.com/NCEAC-TZGfqW4SZBQQKaPQ3qAdOnU2fiBs1A.png" alt="NCEAC — Higher Education Commission" />
          <span className="brand-copy"><strong>CPRS</strong><small>COMPUTING PROFESSIONALS<br />REGISTRATION SYSTEM</small></span>
        </a>
        <div className="sidebar-label">WORKSPACE</div>
        <nav className="primary-nav" aria-label="Main navigation">
          {navItems.map(({ label, icon: Icon }) => (
            <button key={label} className={`nav-item ${section === label ? 'active' : ''}`} disabled={label === 'My application' && !activeMembership} onClick={() => navigate(label)}>
              <Icon size={18} strokeWidth={1.8} /><span>{label}</span>
            </button>
          ))}
        </nav>
        <div className="sidebar-divider" />
        <button className={`nav-item ${section === 'Help & support' ? 'active' : ''}`} onClick={() => navigate('Help & support')}>
          <CircleHelp size={18} strokeWidth={1.8} /><span>Help & support</span>
        </button>
        <div className="sidebar-bottom">
          <div className="support-card">
            <div className="support-icon"><ShieldCheck size={18} /></div>
            <strong>Need a hand?</strong>
            <p>Our registration team is here to help.</p>
            <button onClick={() => navigate('Help & support')}>Visit help centre <ArrowRight size={14} /></button>
          </div>
          <button className="user-profile" onClick={() => navigate('My profile')}>
            <span className="avatar">{initialsOf(currentUser?.name ?? 'Applicant')}</span><span className="user-meta"><strong>{currentUser?.name ?? 'Applicant'}</strong><small>Applicant</small></span><ChevronDown size={16} className="user-chevron" />
          </button>
        </div>
      </aside>

      {mobileNavOpen && <button className="mobile-scrim" aria-label="Close navigation" onClick={() => setMobileNavOpen(false)} />}

      <main className="main-area">
        <header className="topbar">
          <button className="mobile-menu" aria-label="Open navigation" onClick={() => setMobileNavOpen(true)}><Menu size={21} /></button>
          <div className="breadcrumbs"><span>Applicant portal</span><ChevronRight size={14} /><strong>{section}</strong></div>
          <div className="topbar-actions">
            <div className="search-box"><Search size={16} /><input aria-label="Search memberships" placeholder="Search memberships..." value={search} onChange={(event) => { setSearch(event.target.value); setSection('Overview'); setMobileNavOpen(false) }} /><kbd>⌘ K</kbd></div>
            <div className="profile-menu-wrap">
              <button className="topbar-avatar" aria-label="Open profile menu" aria-haspopup="menu" aria-expanded={profileMenuOpen} onClick={() => setProfileMenuOpen((open) => !open)}>{initialsOf(currentUser?.name ?? 'Applicant')}</button>
              {profileMenuOpen && (
                <div className="profile-popover" role="menu">
                  <button type="button" role="menuitem" onClick={() => { setProfileMenuOpen(false); navigate('My profile') }}><UserRound size={16} /> My profile</button>
                  <button type="button" role="menuitem" onClick={logOut}><LogOut size={16} /> Log out</button>
                </div>
              )}
            </div>
          </div>
        </header>

        <div className="page-content">
          {section === 'Overview' && (
            <>
            <div className="welcome-banner">
              <div className="welcome-banner-copy">
                <span>APPLICANT PORTAL</span>
                <h1>Welcome back,<br /><strong>{currentUser?.name ?? 'Applicant'}</strong></h1>
                <p>Your journey towards professional recognition continues.</p>
              </div>
              <button className="button-primary" onClick={() => document.getElementById('pathways-title')?.parentElement?.scrollIntoView({ behavior: 'smooth' })}><Plus size={17} /> Start an application</button>
            </div>

            {notice && <div className="inline-notice" role="status"><CheckCircle2 size={18} />{notice}<button onClick={() => setNotice('')} aria-label="Dismiss"><X size={15} /></button></div>}

            {showDraftNotice && cgCardState === 'started' && (
              <div className="inline-notice" role="status">
                <CheckCircle2 size={18} />Your application draft is ready. Complete the required details to submit it for review.
                <button aria-label="Dismiss notice" onClick={() => setShowDraftNotice(false)}><X size={15} /></button>
              </div>
            )}

            {cgOverviewTimeline && (
              (cgOverviewTimeline.applicationStatus === 4 || cgOverviewTimeline.applicationStatus === 5) && cgOverviewTimeline.verificationStatus === 1 ? (
                <div className="cg-accepted-overview">
                  <section className="panel cg-application-summary" aria-labelledby="cg-application-summary-heading">
                    <div className="cg-summary-heading">
                      <div><h2 id="cg-application-summary-heading">My Application</h2><p>Application progress and details</p></div>
                      <span className="cg-application-status">In Progress</span>
                    </div>
                    <dl className="cg-application-details">
                      <div><dt>Membership Type</dt><dd>Computing Graduate</dd></div>
                      <div><dt>Application ID</dt><dd>{cgFeeChallan?.applicationId ?? '—'}</dd></div>
                      <div><dt>Submitted On</dt><dd>{cgFeeChallan?.submittedOn ? new Date(cgFeeChallan.submittedOn).toLocaleDateString() : '—'}</dd></div>
                    </dl>
                    <div className="cg-progress-heading"><strong>Progress</strong><span>{cgOverviewTimeline.applicationStatus === 5 ? '5 of 7 Stages' : '4 of 7 Stages'}</span></div>
                    <div className="cg-progress-track" role="progressbar" aria-label="Application progress" aria-valuemin={0} aria-valuemax={7} aria-valuenow={cgOverviewTimeline.applicationStatus === 5 ? 5 : 4}><span style={{ width: cgOverviewTimeline.applicationStatus === 5 ? '71.43%' : '57.14%' }} /></div>
                    <ol className="cg-vertical-timeline">
                      {cgOverviewTimelineStages.map((stage) => {
                        const stageState = cgTimelineStageState(stage.id, cgOverviewTimeline)
                        const badge = stageState === 'complete' ? 'Done' : stageState === 'pending' ? 'Pending' : 'Upcoming'
                        return (
                          <li key={stage.id} className={`cg-vertical-timeline-item ${stageState}`}>
                            <span className="cg-vertical-timeline-marker" aria-hidden="true">{stage.id}</span>
                            <div className="cg-vertical-timeline-copy"><strong>{stage.name}</strong><span className={`cg-stage-badge ${stageState}`}>{badge}</span></div>
                          </li>
                        )
                      })}
                    </ol>
                    <button type="button" className="button-secondary cg-view-timeline" onClick={openSubmittedCgApplication}>View Full Application Timeline</button>
                  </section>
                  <section className="panel cg-fee-column" aria-labelledby="cg-fee-challan-heading">
                    <div className="cg-fee-column-heading"><h2 id="cg-fee-challan-heading">Fee Challan</h2><span className="cg-fee-accepted">Accepted</span></div>
                    <div className="cg-fee-accepted-message"><CheckCircle2 size={18} /><p>Your application has been accepted. Please complete the fee payment to continue.</p></div>
                    {cgFeeChallanError && <p className="wizard-error" role="alert">Unable to load challan details: {cgFeeChallanError}</p>}
                    <div className="cg-challan-file-row">
                      <span className="cg-challan-file-icon"><FileText size={17} /></span>
                      <span className="cg-challan-file-name">Fee Challan (Printable)</span>
                      {cgFeeChallan && <a href="/fee-challan" target="_blank" rel="noopener noreferrer" className="cg-challan-download"><Download size={15} /> Download</a>}
                    </div>
                    <div className="cg-fee-details cg-fee-column-details"><div><span>Challan Amount</span><strong>{cgFeeChallan?.amount == null ? '—' : new Intl.NumberFormat('en-PK').format(cgFeeChallan.amount)}</strong></div></div>
                    <p className="cg-fee-deadline">Submit fee details within 15 days</p>
                    {cgFeeChallan?.feeVerificationStatus === 2 && <p className="cg-fee-deadline" role="status">Your fee details are awaiting verification.</p>}
                    {cgFeeChallan?.feeVerificationStatus === 1 && <p className="entry-success" role="status">Your fee payment has been verified.</p>}
                    {cgFeeChallan?.feeVerificationStatus === 3 && cgFeeChallan.feeVerificationComment && <p className="wizard-error" role="alert">Fee payment rejected: {cgFeeChallan.feeVerificationComment}</p>}
                    {paidChallanMessage && <p className="entry-success" role="status">{paidChallanMessage}</p>}
                    {cgFeeChallan?.canUploadPaidChallan && (
                      <form className="cg-paid-challan-form" onSubmit={handlePaidChallanSubmit}>
                        <label htmlFor="cg-paid-challan-file">Upload paid challan image <span className="required-star">*</span></label>
                        <input
                          key={paidChallanInputKey}
                          id="cg-paid-challan-file"
                          type="file"
                          accept=".jpg,.jpeg,.png,image/jpeg,image/png"
                          required
                          aria-describedby="cg-paid-challan-file-help"
                          onChange={(event) => {
                            const file = event.currentTarget.files?.[0] ?? null
                            setPaidChallanError('')
                            setPaidChallanFile(null)
                            if (!file) return
                            if (file.size === 0 || file.size > 500 * 1024) {
                              setPaidChallanError('The image must be 500 KB or smaller.')
                              return
                            }
                            const extension = file.name.split('.').pop()?.toLowerCase()
                            if (!['jpg', 'jpeg', 'png'].includes(extension ?? '') || (file.type && !['image/jpeg', 'image/png'].includes(file.type))) {
                              setPaidChallanError('Choose a JPG or PNG image.')
                              return
                            }
                            setPaidChallanFile(file)
                          }}
                        />
                        <small id="cg-paid-challan-file-help">Required. JPG or PNG, maximum size 500 KB.</small>
                        {paidChallanBankError && <p className="wizard-error" role="alert">Unable to load bank options: {paidChallanBankError}</p>}
                        <label htmlFor="cg-paid-challan-bank">Bank <span className="required-star">*</span></label>
                        <select
                          id="cg-paid-challan-bank"
                          required
                          value={paidChallanBankTypeId}
                          onChange={(event) => setPaidChallanBankTypeId(event.currentTarget.value ? Number(event.currentTarget.value) : '')}
                        >
                          <option value="" disabled>Select a bank</option>
                          {paidChallanBanks.map((bank) => <option key={bank.id} value={bank.id}>{bank.name}</option>)}
                        </select>
                        <label htmlFor="cg-paid-challan-date">Deposit date <span className="required-star">*</span></label>
                        <input
                          id="cg-paid-challan-date"
                          type="date"
                          required
                          value={paidChallanDepositDate}
                          onChange={(event) => setPaidChallanDepositDate(event.currentTarget.value)}
                        />
                        <label htmlFor="cg-paid-challan-amount">Deposit amount <span className="required-star">*</span></label>
                        <input
                          id="cg-paid-challan-amount"
                          type="number"
                          min="1"
                          step="1"
                          required
                          value={paidChallanDepositAmount}
                          onChange={(event) => setPaidChallanDepositAmount(event.currentTarget.value)}
                        />
                        <label htmlFor="cg-paid-challan-address">Bank address (optional)</label>
                        <input
                          id="cg-paid-challan-address"
                          type="text"
                          value={paidChallanBankAddress}
                          onChange={(event) => setPaidChallanBankAddress(event.currentTarget.value)}
                        />
                        {paidChallanError && <p className="wizard-error" role="alert">{paidChallanError}</p>}
                        <button type="submit" className="button-primary" disabled={!paidChallanFile || paidChallanBankTypeId === '' || !paidChallanDepositDate || !Number.isInteger(Number(paidChallanDepositAmount)) || Number(paidChallanDepositAmount) <= 0 || paidChallanSubmitting}>
                          {paidChallanSubmitting ? 'Submitting…' : 'Submit Paid Challan'}
                        </button>
                      </form>
                    )}
                    <div className="cg-fee-column-actions">
                      <button type="button" className="button-secondary" disabled>View Payment Instructions</button>
                    </div>
                  </section>
                </div>
              ) : (
                <>
                  <section className="panel cg-overview-timeline" aria-labelledby="cg-overview-timeline-heading">
                    <div className="panel-heading">
                      <div><h2 id="cg-overview-timeline-heading">Computing Graduate application timeline</h2><p>Track progress through the application stages.</p></div>
                    </div>
                    <ol className="cg-timeline">
                      {cgOverviewTimelineStages.map((stage) => {
                        const stageState = cgTimelineStageState(stage.id, cgOverviewTimeline)
                        const stateLabel = stageState === 'complete' ? 'Done' : stageState === 'pending' ? 'Pending' : stageState === 'rejected' ? 'Rejected' : 'Not reached'
                        return (
                          <li key={stage.id} className={`cg-timeline-item ${stageState}`} aria-disabled={stageState === 'disabled'} aria-current={stageState === 'pending' ? 'step' : undefined}>
                            <span className="cg-timeline-marker" aria-hidden="true">{stageState === 'complete' ? <Check size={14} /> : stage.id}</span>
                            <div className="cg-timeline-copy">
                              <strong>{stage.name}</strong>
                              <span className="cg-timeline-status">{stateLabel}</span>
                            </div>
                          </li>
                        )
                      })}
                    </ol>
                  </section>
                  {cgTimelineStageState(4, cgOverviewTimeline) === 'rejected' && (
                    <section className="wizard-error cg-rejection-overview" role="alert" aria-label="Application rejection reason">
                      <p>{cgOverviewTimeline.verificationComment?.trim() || 'No rejection reason was provided.'}</p>
                      <button type="button" className="button-secondary" onClick={() => { void openRejectedCgApplication() }}>Edit application</button>
                    </section>
                  )}
                  {cgTimelineStageState(5, cgOverviewTimeline) === 'pending' && (
                    <section className="panel cg-fee-challan" aria-labelledby="cg-fee-challan-heading">
                      <div className="cg-fee-challan-heading">
                        <div className="cg-fee-challan-title">
                          <span className="cg-fee-challan-icon"><FileText size={18} /></span>
                          <div><h2 id="cg-fee-challan-heading">Fee Challan</h2><p>Your application has been accepted. Continue by submitting your fee details.</p></div>
                        </div>
                        <span className="cg-fee-accepted">Application accepted</span>
                      </div>
                      <div className="cg-challan-file-row">
                        <span className="cg-challan-file-icon"><FileText size={17} /></span>
                        <span className="cg-challan-file-name">Fee challan</span>
                        <button type="button" className="cg-challan-download" disabled><Download size={15} /> Download</button>
                      </div>
                      <div className="cg-fee-details">
                        <div><span>Amount</span><strong>—</strong></div>
                        <p>Submit fee details within 15 days</p>
                      </div>
                      <div className="cg-fee-actions">
                        <button type="button" className="button-primary" disabled>Upload Paid Challan</button>
                        <button type="button" className="button-secondary" disabled>View Payment Instructions</button>
                      </div>
                    </section>
                  )}
                </>
              )
            )}
            {cgOverviewTimelineError && <p className="wizard-error" role="alert">Unable to load the Computing Graduate application timeline: {cgOverviewTimelineError}</p>}

            <section aria-labelledby="pathways-title">
              <h2 id="pathways-title" className="sr-only">Membership pathways</h2>
              <div className="forest-grid">
                {filteredMembershipOptions.map((item) => (
                  <article key={item.short} className="forest-card">
                    <span className="forest-code" aria-hidden="true">{item.short}</span>
                    <h2>{item.name}</h2>
                    <p>{item.description}</p>
                    <button className="forest-button" onClick={() => { void handleMembershipApply(item.name) }} disabled={item.name === 'Computing Graduate' && cgCardState === 'loading'}>{item.name === 'Computing Graduate'
                      ? cgCardState === 'loading' ? 'Checking…' : cgCardState === 'error' ? 'Retry' : cgCardState === 'notApplied' ? 'Apply for this membership' : cgCardState === 'started' ? 'Continue' : cgCardState === 'submitted' ? 'View my application' : cgCardState === 'rejected' ? 'Edit application' : applications.some((application) => application.membership === item.name && application.draft) ? 'View submitted application' : 'Apply for this membership'
                      : applications.some((application) => application.membership === item.name && application.draft) ? 'View submitted application' : 'Apply for this membership'} <ArrowRight size={15} /></button>
                  </article>
                ))}
              </div>
              {filteredMembershipOptions.length === 0 && (
                <div className="empty-state"><Search size={20} /><strong>No matching membership types</strong><span>Search for Computing Graduate, Computing Professional, Computing Fellow, or Computing Associate.</span></div>
              )}
            </section>
            </>
          )}

          {section === 'My application' && activeMembership && <>
            <div className="welcome-row"><div><div className="eyebrow">MEMBERSHIP APPLICATION</div><h1>{activeMembership}</h1><p>{isViewingSubmittedCgApplication || activeApplication?.membership === activeMembership ? 'This submitted application is available in view-only mode.' : isEditingRejectedCgApplication ? 'Update your application details, then submit it for review.' : 'Complete each step below. You can go back and edit any completed step before submitting.'}</p></div></div>
            {activeMembership === 'Computing Graduate' || activeMembership === 'Computing Associate' || activeMembership === 'Computing Professional'
              ? <MembershipApplication key={`${activeMembership}-${isViewingSubmittedCgApplication ? 'database-submitted' : isEditingRejectedCgApplication ? 'rejected' : activeApplication?.id ?? 'draft'}`} membership={activeMembership} draft={activeApplication?.membership === activeMembership ? activeApplication.draft ?? {} : drafts[activeMembership] ?? {}} readOnly={isViewingSubmittedCgApplication || activeApplication?.membership === activeMembership} rejectionComment={isEditingRejectedCgApplication ? cgOverviewTimeline?.verificationComment ?? (cgOverviewTimelineError ? 'Unable to load the rejection reason.' : null) : undefined} onChange={(next) => updateApplicationDraft(activeMembership, next)} onCancel={() => { setActiveMembership(null); setActiveApplicationId(null); setIsViewingSubmittedCgApplication(false); navigate('Overview') }} onSubmit={submitApplication} onLoadBasicInfo={loadCgBasicInformation} onSaveBasicInfo={saveCgBasicInformation} onLoadMailingInfo={loadCgMailingInformation} onLoadMailingOptions={loadCgMailingOptions} onSaveMailingInfo={saveCgMailingInformation} />
              : <div className="panel portal-pending"><span className="support-icon"><GraduationCap size={19} /></span><h2>{activeMembership} portal</h2><p>This membership application is being set up. The Computing Graduate, Computing Professional, and Computing Associate portals are available now.</p><div className="portal-pending-actions"><button className="button-secondary" onClick={() => { setActiveMembership(null); navigate('Overview') }}><ArrowLeft size={15} /> Back to overview</button><button className="button-primary" onClick={() => applyFor('Computing Professional')}>Apply as Computing Professional <ArrowRight size={15} /></button></div></div>}
          </>}

          {section === 'My profile' && <ProfileView profile={profileData} onSave={(email, phone) => {
            setProfileData((current) => ({ ...current, email, phone }))
            setDrafts((current) => {
              const next = { ...current }
              const memberships: Membership[] = ['Computing Graduate', 'Computing Professional', 'Computing Fellow', 'Computing Associate']
              memberships.forEach((membership) => {
                const draft = next[membership]
                if (draft) next[membership] = { ...draft, email, phone }
              })
              return next
            })
            setNotice('Your email and phone number have been updated.')
          }} notice={notice} onDismiss={() => setNotice('')} />}
          {section === 'Help & support' && <HelpView />}
        </div>
        <ContactDetailsFooter onNavigate={navigate} />
      </main>

    </div>
  )
}

function EntryScreen({ mode, onModeChange, initialMessage, initialError, initialResetToken, onAuthenticated }: {
  mode: 'login' | 'signup'
  onModeChange: (mode: 'login' | 'signup') => void
  initialMessage: string
  initialError: string
  initialResetToken: string
  onAuthenticated: (user: AuthUser) => void
}) {
  const isSignup = mode === 'signup'
  const [signupChoiceOpen, setSignupChoiceOpen] = useState(false)
  const [signupNationality, setSignupNationality] = useState<'Pakistani' | 'Foreigner' | null>(null)
  const [showPassword, setShowPassword] = useState(false)
  const [cnic, setCnic] = useState('')
  const [disclaimerAccepted, setDisclaimerAccepted] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [formMessage, setFormMessage] = useState(initialMessage)
  const [formError, setFormError] = useState(initialError)
  const [forgotOpen, setForgotOpen] = useState(false)
  const [forgotEmail, setForgotEmail] = useState('')
  const [forgotSubmitting, setForgotSubmitting] = useState(false)
  const [forgotMessage, setForgotMessage] = useState('')
  const [forgotError, setForgotError] = useState('')
  const [resetOpen, setResetOpen] = useState(false)
  const [resetToken, setResetToken] = useState(initialResetToken)
  const [resetSubmitting, setResetSubmitting] = useState(false)
  const [resetMessage, setResetMessage] = useState('')
  const [resetError, setResetError] = useState('')

  useEffect(() => {
    if (initialMessage) setFormMessage(initialMessage)
    if (initialError) setFormError(initialError)
  }, [initialMessage, initialError])

  useEffect(() => {
    if (initialResetToken) {
      setResetToken(initialResetToken)
      setResetMessage('')
      setResetError('')
      setResetOpen(true)
    }
  }, [initialResetToken])

  const openForgotPassword = () => {
    setForgotEmail('')
    setForgotMessage('')
    setForgotError('')
    setForgotOpen(true)
  }

  const handleForgotPassword = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (forgotSubmitting) return
    setForgotMessage('')
    setForgotError('')
    setForgotSubmitting(true)
    try {
      const result = await forgotPassword(forgotEmail.trim())
      setForgotMessage(result.message)
    } catch (err) {
      setForgotError(errorMessage(err))
    } finally {
      setForgotSubmitting(false)
    }
  }

  const closeResetPassword = () => {
    if (resetSubmitting) return
    setResetOpen(false)
    setResetToken('')
    setResetMessage('')
    setResetError('')
  }

  const handleResetPassword = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (resetSubmitting) return
    setResetMessage('')
    setResetError('')
    const formData = new FormData(event.currentTarget)
    const email = String(formData.get('resetEmail') ?? '').trim()
    const password = String(formData.get('newPassword') ?? '')
    const confirmNewPassword = String(formData.get('confirmNewPassword') ?? '')
    if (password !== confirmNewPassword) {
      setResetError('The password and confirmation password do not match.')
      return
    }
    setResetSubmitting(true)
    try {
      const result = await resetPassword({ email, password, confirmPassword: confirmNewPassword, code: resetToken })
      setResetMessage(result.message)
    } catch (err) {
      setResetError(errorMessage(err))
    } finally {
      setResetSubmitting(false)
    }
  }

  const chooseAccountType = (nationality: 'Pakistani' | 'Foreigner') => {
    setSignupNationality(nationality)
    setCnic('')
    setDisclaimerAccepted(false)
    setShowPassword(false)
    setFormMessage('')
    setFormError('')
    setSignupChoiceOpen(false)
    onModeChange('signup')
  }

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (submitting) return
    setFormMessage('')
    setFormError('')
    setSubmitting(true)
    const formData = new FormData(event.currentTarget)
    const email = String(formData.get('email') ?? '').trim()
    const password = String(formData.get('password') ?? '')

    try {
      if (isSignup) {
        if (!signupNationality) {
          setFormError('Choose Pakistani or Foreigner before creating your account.')
          return
        }
        const confirmPassword = String(formData.get('confirmPassword') ?? '')
        if (password !== confirmPassword) {
          setFormError('The passwords do not match.')
          return
        }
        const result = await register({
          name: String(formData.get('name') ?? '').trim(),
          fatherName: String(formData.get('fatherOrSpouseName') ?? '').trim(),
          mobileNumber: String(formData.get('phone') ?? '').trim(),
          email,
          password,
          confirmPassword,
          isPakistani: signupNationality === 'Pakistani',
          cnic: signupNationality === 'Pakistani' ? cnic : null,
          passportNumber: signupNationality === 'Foreigner' ? String(formData.get('passport') ?? '').trim() : null,
          acceptedDisclaimer: disclaimerAccepted,
        })
        setFormMessage(result.message)
        setSignupNationality(null)
        setDisclaimerAccepted(false)
        setCnic('')
        setShowPassword(false)
        onModeChange('login')
      } else {
        const user = await login(email, password)
        onAuthenticated(user)
      }
    } catch (err) {
      setFormError(errorMessage(err))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="entry-screen">
      <section className="entry-intro" aria-label="CPRS introduction">
        <a className="entry-brand" href="#home" aria-label="CPRS home">
          <img src="https://hebbkx1anhila5yf.public.blob.vercel-storage.com/NCEAC-TZGfqW4SZBQQKaPQ3qAdOnU2fiBs1A.png" alt="NCEAC — Higher Education Commission" />
          <span><strong>CPRS</strong><small>COMPUTING PROFESSIONALS<br />REGISTRATION SYSTEM</small></span>
        </a>
        <div className="entry-message">
          <span className="entry-kicker">HIGHER EDUCATION COMMISSION</span>
          <h1>Your professional journey, <em>recognized.</em></h1>
          <p>Manage your computing professional registration, membership applications, and profile in one place.</p>
          <div className="entry-feature"><ShieldCheck size={18} /><span>One clear place to follow every step of your registration.</span></div>
        </div>
        <span className="entry-footer">CPRS <i>·</i> Applicant portal</span>
      </section>
      <section className="entry-form-wrap">
        {signupChoiceOpen && (
          <div className="entry-choice-backdrop" onClick={() => setSignupChoiceOpen(false)}>
            <div className="entry-choice-dialog" role="dialog" aria-modal="true" aria-labelledby="signup-choice-title" onClick={(event) => event.stopPropagation()}>
              <span className="entry-form-kicker">CREATE YOUR ACCOUNT</span>
              <h2 id="signup-choice-title">Choose your account type</h2>
              <p>Select the option that applies to you.</p>
              <button type="button" className="entry-choice-option" onClick={() => chooseAccountType('Pakistani')}>1. Pakistani <ArrowRight size={16} /></button>
              <button type="button" className="entry-choice-option" onClick={() => chooseAccountType('Foreigner')}>2. Foreigner <ArrowRight size={16} /></button>
              <button type="button" className="entry-choice-cancel" onClick={() => setSignupChoiceOpen(false)}>Cancel</button>
            </div>
          </div>
        )}
        {forgotOpen && (
          <div className="entry-choice-backdrop" onClick={() => !forgotSubmitting && setForgotOpen(false)}>
            <div className="entry-choice-dialog entry-password-dialog" role="dialog" aria-modal="true" aria-labelledby="forgot-password-title" onClick={(event) => event.stopPropagation()}>
              <span className="entry-form-kicker">PASSWORD RECOVERY</span>
              <h2 id="forgot-password-title">Forgot your password?</h2>
              <p>Enter your email address and we will send you a link to reset your password.</p>
              {forgotMessage && <p className="entry-success" role="status">{forgotMessage}</p>}
              {forgotError && <p className="entry-error" role="alert">{forgotError}</p>}
              {forgotMessage ? (
                <button className="entry-submit" type="button" onClick={() => setForgotOpen(false)}>Back to sign in</button>
              ) : (
                <form onSubmit={handleForgotPassword}>
                  <div className="entry-fields">
                    <label className="entry-field">Email address
                      <input name="forgotEmail" type="email" autoComplete="email" placeholder="name@example.com" value={forgotEmail} onChange={(event) => setForgotEmail(event.target.value)} required />
                    </label>
                  </div>
                  <button className="entry-submit" type="submit" disabled={forgotSubmitting}>{forgotSubmitting ? 'Sending…' : 'Send reset email'}</button>
                  <button className="entry-choice-cancel" type="button" disabled={forgotSubmitting} onClick={() => setForgotOpen(false)}>Cancel</button>
                </form>
              )}
            </div>
          </div>
        )}
        {resetOpen && (
          <div className="entry-choice-backdrop" onClick={closeResetPassword}>
            <div className="entry-choice-dialog entry-password-dialog" role="dialog" aria-modal="true" aria-labelledby="reset-password-title" onClick={(event) => event.stopPropagation()}>
              <span className="entry-form-kicker">RESET PASSWORD</span>
              <h2 id="reset-password-title">Reset your password</h2>
              <p>Enter your email address and choose a new password.</p>
              {resetMessage && <p className="entry-success" role="status">{resetMessage}</p>}
              {resetError && <p className="entry-error" role="alert">{resetError}</p>}
              {resetMessage ? (
                <button className="entry-submit" type="button" onClick={closeResetPassword}>Back to sign in</button>
              ) : (
                <form onSubmit={handleResetPassword}>
                  <div className="entry-fields">
                    <label className="entry-field">Email address
                      <input name="resetEmail" type="email" autoComplete="email" placeholder="name@example.com" required />
                    </label>
                    <label className="entry-field">New password
                      <input name="newPassword" type="password" autoComplete="new-password" placeholder="Enter new password" minLength={6} required />
                    </label>
                    <label className="entry-field">Confirm new password
                      <input name="confirmNewPassword" type="password" autoComplete="new-password" placeholder="Enter new password again" minLength={6} required />
                    </label>
                  </div>
                  <button className="entry-submit" type="submit" disabled={resetSubmitting}>{resetSubmitting ? 'Resetting…' : 'Reset password'}</button>
                  <button className="entry-choice-cancel" type="button" disabled={resetSubmitting} onClick={closeResetPassword}>Cancel</button>
                </form>
              )}
            </div>
          </div>
        )}
        <form className={`entry-form ${isSignup ? 'entry-form-scrollable' : ''}`} onSubmit={handleSubmit}>
          <span className="entry-form-kicker">APPLICANT PORTAL</span>
          <h2>{isSignup ? 'Create your account' : 'Welcome back'}</h2>
          <p className="entry-form-description">{isSignup ? 'Enter your details to create your applicant account.' : 'Sign in to continue to your registration workspace.'}</p>
          {formMessage && <p className="entry-success" role="status">{formMessage}</p>}
          {formError && <p className="entry-error" role="alert">{formError}</p>}
          <div className="entry-fields">
            {isSignup && (
              <>
                <label className="entry-field">Name<input name="name" autoComplete="name" placeholder="Your full name" required /></label>
                <label className="entry-field">Father's name<input name="fatherOrSpouseName" autoComplete="off" placeholder="Father's full name" required /></label>
                <label className="entry-field">Number<input name="phone" type="tel" autoComplete="tel" placeholder="+92 300 0000000" required /></label>
                {signupNationality === 'Foreigner' ? (
                  <>
                    <label className="entry-field">Passport number<input name="passport" autoComplete="off" required /></label>
                    <label className="entry-field">Nationality
                      <select name="nationality" defaultValue="" required>
                        <option value="" disabled>Select nationality</option>
                        {nationalities.map((nationality) => <option key={nationality}>{nationality}</option>)}
                      </select>
                    </label>
                  </>
                ) : (
                  <label className="entry-field">CNIC<input name="cnic" inputMode="numeric" autoComplete="off" placeholder="00000-0000000-0" value={cnic} onChange={(event) => setCnic(formatCnic(event.target.value))} required /></label>
                )}
              </>
            )}
            <label className="entry-field">Email address<input name="email" type="email" autoComplete="email" placeholder="name@example.com" required /></label>
            <label className="entry-field">Password
              <span className="entry-password-input">
                <input name="password" type={showPassword ? 'text' : 'password'} autoComplete={isSignup ? 'new-password' : 'current-password'} placeholder="Enter your password" minLength={isSignup ? 8 : undefined} required />
                <button className="entry-password-toggle" type="button" aria-label={showPassword ? 'Hide password' : 'Show password'} aria-pressed={showPassword} onClick={() => setShowPassword((visible) => !visible)}>
                  {showPassword ? <EyeOff size={19} aria-hidden="true" /> : <Eye size={19} aria-hidden="true" />}
                </button>
              </span>
            </label>
            {isSignup && (
              <label className="entry-field">Confirm password
                <input name="confirmPassword" type={showPassword ? 'text' : 'password'} autoComplete="new-password" placeholder="Re-enter your password" minLength={8} required />
              </label>
            )}
          </div>
          {!isSignup && <button className="entry-forgot" type="button" onClick={openForgotPassword}>Forgot password?</button>}
          {isSignup && (
            <section className="signup-disclaimer" aria-labelledby="signup-disclaimer-title">
              <h3 id="signup-disclaimer-title">Disclaimer</h3>
              <label>
                <input type="checkbox" name="disclaimerConsent" checked={disclaimerAccepted} onChange={(event) => setDisclaimerAccepted(event.target.checked)} required />
                <span>
                  <span>I Agree all given information is correct &amp; authentic. NCEAC has rights to cancel membership &amp; ban for future and also rights to take legal action on identity stealing.</span>
                  <span>I Agree NCEAC has rights to share your information with HEC, universities and Industries.</span>
                </span>
              </label>
            </section>
          )}
          <button className="entry-submit" type="submit" disabled={submitting || (isSignup && !disclaimerAccepted)}>
            {submitting ? (isSignup ? 'Creating account…' : 'Signing in…') : (isSignup ? 'Create account' : 'Sign in')} <ArrowRight size={16} />
          </button>
          <p className="entry-switch">{isSignup ? 'Already have an account?' : 'New to CPRS?'} <button type="button" onClick={() => {
            if (isSignup) {
              setFormMessage('')
              setFormError('')
              setSignupNationality(null)
              setDisclaimerAccepted(false)
              setCnic('')
              setShowPassword(false)
              onModeChange('login')
            } else {
              setFormMessage('')
              setFormError('')
              setSignupChoiceOpen(true)
            }
          }}>{isSignup ? 'Sign in' : 'Create an account'}</button></p>
          <p className="entry-demo-note">Your account is securely managed by the CPRS registration system.</p>
        </form>
      </section>
    </main>
  )
}

function ContactDetailsFooter({ onNavigate }: { onNavigate: (section: Section) => void }) {
  return (
    <footer className="contact-details-footer">
      <div className="footer-brand">
        <div className="footer-brand-lockup">
          <img src="https://hebbkx1anhila5yf.public.blob.vercel-storage.com/NCEAC-TZGfqW4SZBQQKaPQ3qAdOnU2fiBs1A.png" alt="" />
          <div><strong>CPRS</strong><span>Computing Professionals<br />Registration System</span></div>
        </div>
      </div>
      <div className="footer-quick-links">
        <h2><Link2 size={16} /> Quick Links</h2>
        <nav aria-label="Footer navigation">
          <button type="button" onClick={() => onNavigate('Overview')}>Overview</button>
          <button type="button" onClick={() => onNavigate('My profile')}>My profile</button>
          <button type="button" onClick={() => onNavigate('Help & support')}>Help &amp; support</button>
        </nav>
      </div>
      <div className="footer-contact">
        <h2><Mail size={16} /> Contact Us</h2>
        <address><MapPin size={15} /><span>NCEAC Secretariat, Room No. 14-015, N-Block, HEC, H-8/1, Islamabad, Pakistan</span></address>
        <a href="mailto:info@nceac.org.pk"><Mail size={15} /> info@nceac.org.pk</a>
        <a href="https://www.nceac.org.pk" target="_blank" rel="noreferrer"><Globe size={15} /> www.nceac.org.pk</a>
        <a href="tel:+9251908027712"><Phone size={15} /> 051-90802771-2</a>
      </div>
      <div className="footer-developers">
        <h2><Mail size={16} /> Developers&apos; Contact</h2>
        <a href="mailto:areebanaeem267@gmail.com">areebanaeem267@gmail.com</a>
        <a href="mailto:mominaishtiaq061@gmail.com">mominaishtiaq061@gmail.com</a>
      </div>
      <svg className="footer-skyline" viewBox="0 0 240 100" fill="none" aria-hidden="true">
        <path d="M4 94h232M12 94V58h24v36m-18-36V45h12v13m-8-13V32h4v13m-8 22h4m6 0h4m-10 9h4m6 0h4M45 94V70h20v24m-15-24V54h10v16m-7-16V40h4v14m-8 29h4m6 0h4M74 94V48h25v46m-19-46V35h13v13m-9-13V23h5v12m-10 34h5m8 0h5m-18 10h5m8 0h5M108 94V62h18v32m-13-32V50h8v12m-8 25h4m6 0h4M136 94V42h26v52m-19-52V29h12v13m-8-13V17h4v12m-11 38h5m8 0h5m-18 10h5m8 0h5M171 94V57h20v37m-15-37V44h10v13m-7-13V34h4v10m-9 24h4m6 0h4m-10 9h4m6 0h4M198 94V48h24v46m-18-46V34h12v14m-8-14V22h4v12m-10 36h5m7 0h5m-17 10h5m7 0h5" stroke="currentColor" strokeWidth="1.2" />
      </svg>
    </footer>
  )
}

function ProfileView({ profile, onSave, notice, onDismiss }: { profile: Draft; onSave: (email: string, phone: string) => void; notice: string; onDismiss: () => void }) {
  const [email, setEmail] = useState(profile.email ?? '')
  const [phone, setPhone] = useState(profile.phone ?? '')
  const profileValue = (...keys: string[]) => keys.map((key) => profile[key]?.trim()).find(Boolean) ?? '—'
  const profileAddress = (...keys: string[]) => {
    const values = keys.map((key) => profile[key]?.trim()).filter((value): value is string => Boolean(value))
    return values.length ? values.join(', ') : '—'
  }
  const profilePercentage = (obtainedKey: string, totalKey: string) => {
    const obtained = Number(profile[obtainedKey])
    const total = Number(profile[totalKey])
    if (!profile[obtainedKey] || !total || obtained < 0 || obtained > total) return '—'
    return `${((obtained / total) * 100).toFixed(2)}%`
  }
  const cpEducationDetails = profile.cpEducationRoute === 'BS' ? [
    ['BS university / institute', profileValue('cpBsInstitute')],
    ['BS program', profileValue('cpBsProgram')],
    ['BS completion year', profileValue('cpBsPassingYear')],
    ['University accreditation status (temporary manual check)', profileValue('cpUniversityAccredited')],
    ['BS transcript file', profileValue('cpBsTranscript')],
    ['BS degree certificate file', profileValue('cpBsDegree')],
  ] : profile.cpEducationRoute === 'BA' ? [
    ['BA university / institute', profileValue('cpBaInstitute')],
    ['BA program', profileValue('cpBaProgram')],
    ['BA completion year', profileValue('cpBaPassingYear')],
    ['BA transcript file', profileValue('cpBaTranscript')],
    ['BA degree certificate file', profileValue('cpBaDegree')],
    ['Master’s university / institute', profileValue('cpMastersInstitute')],
    ['Master’s program', profileValue('cpMastersProgram')],
    ['Master’s completion year', profileValue('cpMastersPassingYear')],
    ['Master’s transcript file', profileValue('cpMastersTranscript')],
    ['Master’s degree certificate file', profileValue('cpMastersDegree')],
  ] : []
  const cpDetails = profile.cpEducationRoute ? [
    ['CP qualification route', profileValue('cpEducationRoute')],
    ...cpEducationDetails,
    ['PCE passed', profileValue('cpPcePassed')],
    ['CP experience letter file', profileValue('cpExperienceLetter')],
    ['PCE result file', profileValue('cpPceResult')],
    ['HEC-attested degree file', profileValue('cpHecAttestedDegree')],
  ] : []
  const professionalDetails = [
    ['Highest computing qualification', profileValue('ugProgram')],
    ['Institute', profileValue('ugInstitute')],
    ...cpDetails,
    ['Institute type', profileValue('ugInstituteType')],
    ['Admission year', profileValue('ugIntakeYear')],
    ['Admission session', profileValue('ugIntakeSession')],
    ['Passing year', profileValue('ugPassingYear')],
    ['CGPA', profileValue('ugObtainedCgpa', 'ugTotalCgpa') === '—' ? '—' : `${profileValue('ugObtainedCgpa')} / ${profileValue('ugTotalCgpa')}`],
    ['HEC-attested degree', profileValue('ugHecAttested')],
    ['HEC ticket number', profileValue('ugTicketNumber')],
    ['NCEAC-accredited university', profileValue('nceacAccredited')],
    ['Matric / O-Level certification', profileValue('matricCertification')],
    ['Matric / O-Level board', profileValue('matricBoard')],
    ['Matric / O-Level passing year', profileValue('matricYear')],
    ['Matric / O-Level marks', profileValue('matricObtained', 'matricTotal') === '—' ? '—' : `${profileValue('matricObtained')} / ${profileValue('matricTotal')}`],
    ['Matric / O-Level percentage', profilePercentage('matricObtained', 'matricTotal')],
    ['Matric / O-Level certificate file', profileValue('matricCertificate')],
    ['Intermediate / A-Level certification', profileValue('interCertification')],
    ['Intermediate / A-Level board', profileValue('interBoard')],
    ['Intermediate first-year passing year', profileValue('interPart1Year')],
    ['Intermediate second-year passing year', profileValue('interPart2Year')],
    ['Intermediate / A-Level marks', profileValue('interObtained', 'interTotal') === '—' ? '—' : `${profileValue('interObtained')} / ${profileValue('interTotal')}`],
    ['Intermediate / A-Level percentage', profilePercentage('interObtained', 'interTotal')],
    ['Intermediate / A-Level marksheet file', profileValue('interMarksheet')],
    ['Intermediate / A-Level certificate file', profileValue('interCertificate')],
    ['Transcript file — page 1', profileValue('ugTranscript1')],
    ['Transcript file — page 2', profileValue('ugTranscript2')],
    ['Degree file', profileValue('ugDegree')],
    ['Currently employed', profileValue('employed')],
    ['Employer', profileValue('empEmployer')],
    ['Designation', profileValue('empDesignation')],
    ['Experience (years)', profileValue('empYears')],
    ['Employment type', profileValue('empType')],
    ['Work contact number', profileValue('empContact')],
    ['Minimum salary', profileValue('empMinSalary')],
    ['Maximum salary', profileValue('empMaxSalary')],
    ['Joining date', profileValue('empJoining')],
    ['Leaving date', profileValue('empLeaving')],
    ['Final year project', profileValue('fypTitle')],
  ]

  return (
    <>
      <div className="welcome-row">
        <div><div className="eyebrow">APPLICANT WORKSPACE</div><h1>My profile</h1><p>Your application details are shown here. Only your email and phone number can be changed.</p></div>
      </div>
      {notice && <div className="inline-notice" role="status"><CheckCircle2 size={18} />{notice}<button onClick={onDismiss} aria-label="Dismiss"><X size={15} /></button></div>}
      <div className="profile-layout profile-layout-single">
        <form className="panel profile-view-panel" onSubmit={(event) => { event.preventDefault(); onSave(email, phone) }}>
          <div className="panel-heading"><div><h2>Personal information</h2><p>Details entered in your account and application forms.</p></div><button className="button-primary" type="submit"><Check size={16} /> Save contact details</button></div>
          <dl className="profile-details">
            <div><dt>Name</dt><dd>{profileValue('fullName')}</dd></div>
            <div><dt>Father's name</dt><dd>{profileValue('fatherName', 'fatherOrSpouseName')}</dd></div>
            <div><dt>Spouse&apos;s name</dt><dd>{profileValue('spouseName')}</dd></div>
            <div><dt>Mother&apos;s name</dt><dd>{profileValue('motherName')}</dd></div>
            <div><dt>CNIC / passport number</dt><dd>{profileValue('cnic', 'passport')}</dd></div>
            <div><dt>Nationality</dt><dd>{profileValue('nationality')}</dd></div>
            <div><dt>Date of birth</dt><dd>{profileValue('dob')}</dd></div>
            <div><dt>Gender</dt><dd>{profileValue('gender')}</dd></div>
            <div><dt>Religion</dt><dd>{profileValue('religion')}</dd></div>
            <div><dt>Marital status</dt><dd>{profileValue('maritalStatus')}</dd></div>
            <div><dt>Domicile</dt><dd>{profileAddress('domicileProvince', 'domicileDistrict', 'domicileCity')}</dd></div>
            <div><dt>Email address</dt><dd><input className="profile-contact-input" type="email" autoComplete="email" required value={email} onChange={(event) => setEmail(event.target.value)} /></dd></div>
            <div><dt>Phone number</dt><dd><input className="profile-contact-input" type="tel" autoComplete="tel" required value={phone} onChange={(event) => setPhone(event.target.value)} /></dd></div>
            <div className="profile-details-wide"><dt>Mailing address</dt><dd>{profileAddress('mailingAddress', 'mailingCity', 'mailingDistrict', 'mailingProvince')}</dd></div>
            <div className="profile-details-wide"><dt>Permanent address</dt><dd>{profile.permanentSame === 'yes' ? 'Same as mailing address' : profileAddress('permanentAddress', 'permanentCity', 'permanentDistrict', 'permanentProvince')}</dd></div>
            <div><dt>Profile photo file</dt><dd>{profileValue('docPhoto')}</dd></div>
            <div><dt>CNIC front file</dt><dd>{profileValue('docCnicFront')}</dd></div>
            <div><dt>CNIC back file</dt><dd>{profileValue('docCnicBack')}</dd></div>
            <div><dt>Domicile certificate file</dt><dd>{profileValue('docDomicile')}</dd></div>
          </dl>

          <div className="form-divider" />
          <div className="panel-heading profile-section-heading"><div><h2>Professional information</h2><p>Qualification and experience details entered in your application forms.</p></div></div>
          <dl className="profile-details">
            {professionalDetails.map(([label, value]) => <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}
          </dl>
        </form>
      </div>
    </>
  )
}

function HelpView() {
  const questions: { question: string; answer: ReactNode }[] = [
    { question: 'Q1. What types of registration does NCEAC offer?', answer: <p>NCEAC registers computing professionals in four categories: Computing Graduate (CG), Computing Professional (CP), Computing Fellow (CF), and Computing Associate (CA).</p> },
    { question: 'Q2. Who can register as a Computing Graduate?', answer: <p>Anyone who has graduated from an accredited computing program in Pakistan, or from an HEC-recognized foreign university. Graduates of non-accredited programs in Pakistan are not eligible.</p> },
    { question: 'Q3. How do I apply as a Computing Graduate from a Pakistani university?', answer: <><p>Apply individually through the portal.</p><ul><li>If your institute has provided your data, fill in the form and pay the fee.</li><li>If your institute has not provided your data, you must also get your degree attested by HEC and upload it to the portal.</li></ul><p>The council verifies your degree and payment, then allocates your registration number.</p></> },
    { question: 'Q4. I graduated from a foreign university. How do I apply?', answer: <p>Fill in the form and upload your degree details. If your university is not listed in the system, email us to request that it be added. The council will verify your degree and payment before issuing a registration number.</p> },
    { question: 'Q5. Who can register as a Computing Professional (CP)?', answer: <><p>You must meet one of these conditions:</p><ul><li>5 years of relevant computing experience after 16 years of education from an accredited program.</li><li>7 years of relevant computing experience after 16 years of education from a non-accredited program.</li><li>5 years of relevant computing experience plus a pass in the NCEAC Professional Competence Exam (PCE).</li></ul></> },
    { question: 'Q6. How do I apply for CP if I am already a Computing Graduate?', answer: <p>Fill in the form and upload your experience letter. The council verifies the letter and your payment, then allocates your CP registration number.</p> },
    { question: 'Q7. How do I apply for CP if I am not a Computing Graduate member but graduated from an accredited program?', answer: <p>Fill in the form, provide your degree information, and upload your attested degree and experience letter. The council verifies these along with your payment.</p> },
    { question: 'Q8. How do I apply for CP with a degree from a non-accredited program?', answer: <><p>Fill in the form, provide your degree details, and upload your HEC-attested degree.</p><ul><li>With 7 years of experience: the council verifies your information and payment, then issues your registration number.</li><li>With 5 years of experience plus PCE: select your exam date. The council verifies your information and payment before the exam, and you receive a registration number once you pass.</li></ul></> },
    { question: 'Q9. What is the Professional Competence Exam (PCE)?', answer: <p>The PCE is an exam NCEAC holds for computing graduates from non-accredited programs. The schedule is published on the NCEAC website. The fee is Rs 2,000 per attempt.</p> },
    { question: 'Q10. How is my experience letter verified?', answer: <p>Council staff review it manually. The form includes a declaration that all the information you provide is true. If any irregularity is found, your membership will be cancelled and legal action may be taken.</p> },
    { question: 'Q11. Who can register as a Computing Associate (CA)?', answer: <p>People who do not have a graduate qualification in computing but work in the computing field or industry, for example as computer operators or computing associates. You must provide proof to support your application, which council staff verify manually.</p> },
    { question: 'Q12. I have a non-computing degree but a higher degree in computing. Can I register as a CA?', answer: <><p>No. CA is only for people who have no computing degree.</p><ul><li>If you have the required experience, apply as a Computing Professional (CP).</li><li>If you do not have the experience yet, you cannot register as a CP until you meet the experience requirement (see Q5). If your computing degree is from an accredited program, you can register as a Computing Graduate (CG) in the meantime.</li></ul></> },
    { question: 'Q13. Can I hold more than one membership?', answer: <p>No. You can hold only one membership category at a time. When you qualify for a higher category, you can upgrade to it, for example from CG to CP.</p> },
    { question: 'Q14. What are the registration fees?', answer: <div className="faq-table-wrap"><table className="faq-fee-table"><thead><tr><th>Category</th><th>Annual Fee</th><th>Life Membership</th></tr></thead><tbody><tr><td>Computing Graduate (CG)</td><td>Rs 1,050</td><td>Rs 5,050</td></tr><tr><td>Upgrade from CG to CP</td><td>–</td><td>Rs 5,050</td></tr><tr><td>CP (if not already a CG)</td><td>–</td><td>Rs 10,050</td></tr><tr><td>Professional Competence Exam (PCE)</td><td>Rs 2,000 per attempt</td><td>–</td></tr><tr><td>Computing Fellow (CF)</td><td>Rs 3,050</td><td>Rs 15,050</td></tr><tr><td>Computing Associate (CA)</td><td>Rs 2,050</td><td>Rs 10,050</td></tr></tbody></table></div> },
    { question: 'Q15. How can I pay the fee?', answer: <p>Deposit or transfer it to the NCEAC bank account through online e-banking, an ATM, or a mobile banking app. For online transfers, attach the transfer details, such as the confirmation email or PDF from your bank.</p> },
    { question: 'Q16. How is my payment verified?', answer: <p>The accounts officer checks it manually against the bank statement.</p> },
    { question: 'Q17. How do I register?', answer: <p>Follow the instructions on the online Registration Portal. Fill in the form, upload the required documents and fee receipt, and submit. Once approved, you receive a unique membership number.</p> },
    { question: 'Q18. What information do I need for the application form?', answer: <ul><li>Name and father&apos;s name</li><li>NIC number, or passport number if applicable</li><li>Province, city, and address</li><li>Email and cell number</li><li>Highest degree, university or institute, and campus</li><li>Year of admission, year of completion, and degree award date</li><li>Fee receipt</li></ul> },
    { question: 'Q19. What happens after my application is submitted?', answer: <p>The council verifies the accreditation status of your university, program, and batch, and checks the data you entered. It then approves or declines your application. If it is declined, the reason is shared with you. If it is approved, your membership number is generated.</p> },
    { question: 'Q20. Will I get a registration card?', answer: <p>Yes. After approval, your data is saved in NCEAC records and a registration card is issued.</p> },
    { question: 'Q21. What if I lose my registration card?', answer: <p>Upload a copy of the police report (FIR) confirming the loss. The council verifies it and your payment, then issues a replacement card.</p> },
  ]

  return (
    <>
      <div className="welcome-row"><div><div className="eyebrow">WE&apos;RE HERE TO HELP</div><h1>Help &amp; support</h1><p>Guidance for your registration and membership journey.</p></div></div>
      <div className="help-layout">
        <section className="panel faq-panel">
          <div className="panel-heading"><div><h2>Frequently asked questions</h2><p>Answers to common registration and membership questions.</p></div></div>
          {questions.map(({ question, answer }) => <details className="faq-item" key={question}><summary>{question}<ChevronDown size={17} /></summary><div className="faq-answer">{answer}</div></details>)}
        </section>
        <aside className="help-aside">
          <div className="help-contact"><span className="support-icon"><UsersRound size={19} /></span><h2>Contact the registration team</h2><p>For registration support, email the NCEAC team.</p><a href="mailto:info@nceac.org.pk">info@nceac.org.pk <ArrowUpRight size={14} /></a></div>
          <div className="help-hours"><Clock3 size={17} /><div><strong>Office hours</strong><span>Monday–Friday, 8 AM–4 PM</span></div></div>
        </aside>
      </div>
    </>
  )
}

export default App
