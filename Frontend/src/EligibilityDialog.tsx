import { useEffect, useRef, useState } from 'react'
import { CheckCircle2, GraduationCap, X } from 'lucide-react'
import { ApiError, getCgAasLookups, type CgAasLookups } from './api'

type EligibilityMembership = 'Computing Graduate' | 'Computing Professional' | 'Computing Associate'
type NceacUniversityDetails = {
  nceacAccredited: boolean
  instituteId: number
  programCategoryId: number
  universityName: string
  programName: string
  batchYear: number
  batch: string
  sessionId: number
  session: string
  completionYear: number
}

const eligibilityDetails: Record<EligibilityMembership, { criteria: string[]; fees: { label: string; amount: string }[] }> = {
  'Computing Graduate': {
    criteria: [
      'Computing Graduate (CG) should have graduated from an accredited computing program from Pakistan, or from an HEC recognized foreign university.',
      'Those Computing Graduate (CG) who must have completed their degree and have transcript or degree in hand.',
    ],
    fees: [
      { label: 'Annual Fee', amount: '1,050/- PKR' },
      { label: 'Life Membership', amount: '5,050/- PKR' },
      { label: 'Urgent Membership Fee', amount: '2,000/- PKR' },
    ],
  },
  'Computing Associate': {
    criteria: [
      'Computing Associate (CA) is open to computing professionals who do not hold a graduate qualification in Computing but work in the computing industry or field (for example as computer operators or computing associates), with proof to support the application.',
      'Computing graduates from non-accredited institutions may also register as CA (cards issued to those who graduated up to Fall 2026).',
    ],
    fees: [
      { label: 'Annual Fee', amount: '1,000/- PKR' },
      { label: 'Life Membership', amount: '10,000/- PKR' },
      { label: 'Proposed annual fee (not approved)', amount: '2,050/- PKR' },
      { label: 'Proposed life fee (not approved)', amount: '10,050/- PKR' },
    ],
  },
  'Computing Professional': {
    criteria: [
      'Computing Professional (CP) is open to computing graduates who have earned five (5) years of relevant computing experience after completing 16 years of education from an accredited program, with proof (experience letter) to support the application.',
      'Computing graduates from non-accredited programs may register as CP after earning seven (7) years of relevant computing experience after completing 16 years of education, with HEC-attested degree and experience letter.',
      'Computing graduates from non-accredited programs with five (5) years of relevant computing experience may register as CP after passing the Professional Competence Exam (PCE) conducted by NCEAC. The PCE fee is Rs 2,000 per attempt.',
    ],
    fees: [
      { label: 'Upgrade from Computing Graduate (CG) — Life Membership', amount: '5,000/- PKR' },
      { label: 'Proposed upgrade life fee (not approved)', amount: '5,050/- PKR' },
      { label: 'CP (if not already a Computing Graduate) — Life Membership', amount: '10,000/- PKR' },
      { label: 'Proposed CP life fee (not approved)', amount: '10,050/- PKR' },
      { label: 'Professional Competence Exam (PCE) — per attempt', amount: '2,000/- PKR' },
    ],
  },
}

export function EligibilityDialog({ membership, onAgree, onClose }: { membership: EligibilityMembership; onAgree: (details: NceacUniversityDetails | null) => Promise<void> | void; onClose: () => void }) {
  const agreeRef = useRef<HTMLButtonElement>(null)
  const { criteria, fees } = eligibilityDetails[membership]
  const [nceacAccredited, setNceacAccredited] = useState(false)
  const [lookups, setLookups] = useState<CgAasLookups | null>(null)
  const [lookupError, setLookupError] = useState('')
  const [submitError, setSubmitError] = useState('')
  const [canRetry, setCanRetry] = useState(false)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [verificationStatus, setVerificationStatus] = useState<'idle' | 'verifying' | 'error'>('idle')
  const [instituteId, setInstituteId] = useState('')
  const [instituteSearch, setInstituteSearch] = useState('')
  const selectedInstituteRef = useRef<{ id: number; name: string } | null>(null)
  const [instituteDropdownOpen, setInstituteDropdownOpen] = useState(false)
  const [highlightedInstituteIndex, setHighlightedInstituteIndex] = useState(0)
  const [programCategoryId, setProgramCategoryId] = useState('')
  const [batchYear, setBatchYear] = useState('')
  const [sessionId, setSessionId] = useState('')
  const [completionYear, setCompletionYear] = useState('')
  const currentYear = new Date().getFullYear()
  const completionYearNumber = Number(completionYear)
  const minimumCompletionYear = Number(batchYear) + 4
  const filteredInstitutes = (lookups?.institutes ?? []).filter((institute) =>
    institute.name.toLocaleLowerCase().includes(instituteSearch.trim().toLocaleLowerCase()),
  )
  const completionYearError = completionYear && batchYear && sessionId !== ''
    ? !Number.isInteger(completionYearNumber)
      ? 'Enter a whole completion year.'
      : completionYearNumber < minimumCompletionYear
        ? `Completion year must be at least 4 years after the batch year (${minimumCompletionYear} or later).`
        : completionYearNumber > currentYear
          ? `Completion year cannot be later than ${currentYear}.`
          : ''
    : ''
  const detailsComplete = Number(instituteId) > 0 && Number(programCategoryId) > 0 && Number(batchYear) >= 1975 && sessionId !== '' && completionYear !== '' && Number.isInteger(completionYearNumber) && completionYearNumber >= minimumCompletionYear && completionYearNumber <= currentYear
  const canAgree = membership !== 'Computing Graduate' || (nceacAccredited && detailsComplete && lookups !== null && !lookupError)
  const agreeDisabledReasons = membership !== 'Computing Graduate' ? [] : [
    ...(!nceacAccredited ? ['Confirm that your university is NCEAC-accredited.'] : []),
    ...(Number(instituteId) <= 0 ? ['Select a university from the search suggestions; typed text alone is not selected.'] : []),
    ...(Number(programCategoryId) <= 0 ? ['Select a program.'] : []),
    ...(Number(batchYear) < 1975 ? ['Select a valid batch year.'] : []),
    ...(sessionId === '' ? ['Select a session.'] : []),
    ...(completionYear === '' ? ['Enter your completion year.'] : []),
    ...(completionYear !== '' && !Number.isInteger(completionYearNumber) ? ['Completion year must be a whole number.'] : []),
    ...(completionYear !== '' && batchYear !== '' && completionYearNumber < minimumCompletionYear ? [`Completion year must be ${minimumCompletionYear} or later for this batch.`] : []),
    ...(completionYear !== '' && Number.isInteger(completionYearNumber) && completionYearNumber > currentYear ? [`Completion year cannot be later than ${currentYear}.`] : []),
    ...(!lookups && !lookupError ? ['University and program choices are still loading.'] : []),
    ...(Boolean(lookupError) ? [`Eligibility choices could not be loaded: ${lookupError}`] : []),
  ]

  const clearVerificationError = () => {
    setSubmitError('')
    setCanRetry(false)
    setVerificationStatus('idle')
  }

  const selectInstitute = (id: number, name: string) => {
    clearVerificationError()
    selectedInstituteRef.current = { id, name }
    setInstituteId(String(id))
    setInstituteSearch(name)
    setInstituteDropdownOpen(false)
  }

  useEffect(() => {
    if (membership !== 'Computing Graduate') return

    let isCurrent = true
    getCgAasLookups()
      .then((result) => {
        if (isCurrent) setLookups(result)
      })
      .catch((error: unknown) => {
        if (isCurrent) setLookupError(error instanceof Error ? error.message : 'Could not load eligibility choices.')
      })
    return () => { isCurrent = false }
  }, [membership])

  const handleAgree = async () => {
    clearVerificationError()
    setIsSubmitting(true)
    try {
      if (membership === 'Computing Graduate') {
        setVerificationStatus('verifying')
        const selectedInstitute = lookups?.institutes.find((option) => option.id === Number(instituteId))
        const selectedProgram = lookups?.programCategories.find((option) => option.id === Number(programCategoryId))
        const selectedBatch = lookups?.batchYears.find((option) => option.id === Number(batchYear))
        const selectedSession = lookups?.sessions.find((option) => option.id === Number(sessionId))
        if (!selectedInstitute || !selectedProgram || !selectedBatch || !selectedSession) {
          setVerificationStatus('error')
          setSubmitError('We could not verify your details. Please check your university, program, batch and session.')
          return
        }
        try {
          await onAgree({
            nceacAccredited,
            instituteId: selectedInstitute.id,
            programCategoryId: selectedProgram.id,
            universityName: selectedInstitute.name,
            programName: selectedProgram.name,
            batchYear: selectedBatch.id,
            batch: selectedBatch.name,
            sessionId: selectedSession.id,
            session: selectedSession.name,
            completionYear: Number(completionYear),
          })
          setVerificationStatus('idle')
        } catch (verificationError) {
          const retryable = verificationError instanceof ApiError &&
            (verificationError.status === 0 || verificationError.status === 503)
          setVerificationStatus('error')
          setCanRetry(retryable)
          setSubmitError(retryable
            ? 'AAS is not responding. Please try again.'
            : verificationError instanceof Error
              ? verificationError.message
              : 'We could not verify your details. Please check your university, program, batch and session.')
        }
      } else {
        await onAgree(null)
        setVerificationStatus('idle')
      }
    } catch (error) {
      setVerificationStatus('error')
      setSubmitError(error instanceof Error ? error.message : 'The application could not be started.')
    } finally {
      setIsSubmitting(false)
    }
  }

  useEffect(() => {
    agreeRef.current?.focus()
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', handleKey)
    return () => document.removeEventListener('keydown', handleKey)
  }, [onClose])

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div
        className="application-modal eligibility-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="eligibility-title"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="modal-top">
          <span className="modal-icon"><GraduationCap size={20} /></span>
          <button className="icon-button modal-close" onClick={onClose} aria-label="Close eligibility criteria"><X size={18} /></button>
        </div>
        <p className="eyebrow">{membership}</p>
        <h2 id="eligibility-title">Eligibility criteria</h2>
        <p className="modal-intro">Please confirm you meet the following requirements before starting your application.</p>

        {membership === 'Computing Graduate' ? (
          <>
            <ol className="eligibility-list">
              <li>
                <span className="eligibility-marker" aria-hidden="true">a)</span>
                <p>{criteria[0]}</p>
              </li>
            </ol>
            <div className="eligibility-verification">
              <label className="wizard-check">
                <input type="checkbox" checked={nceacAccredited} required aria-required="true" onChange={(event) => {
                  const checked = event.target.checked
                  clearVerificationError()
                  setNceacAccredited(checked)
                  if (!checked) {
                    selectedInstituteRef.current = null
                    setInstituteId('')
                    setInstituteSearch('')
                    setProgramCategoryId('')
                    setBatchYear('')
                    setSessionId('')
                    setCompletionYear('')
                  }
                }} />
                <span>Is your university accredited by NCEAC? <span className="required-star" aria-label="required">*</span></span>
              </label>
              {nceacAccredited ? (
                <>
                  <h3 className="eligibility-subheading">Verify your identity</h3>
                  <div className="wizard-grid eligibility-university-fields">
                    <label className="form-field wizard-field">
                      <span>University</span>
                      <div className="eligibility-university-picker">
                        <input
                          type="search"
                          role="combobox"
                          aria-autocomplete="list"
                          aria-expanded={instituteDropdownOpen}
                          aria-controls="eligibility-university-options"
                          aria-activedescendant={instituteDropdownOpen && filteredInstitutes[highlightedInstituteIndex] ? `eligibility-university-${filteredInstitutes[highlightedInstituteIndex].id}` : undefined}
                          aria-label="Search university names"
                          aria-required="true"
                          value={instituteSearch}
                          placeholder="Search any part of the university name"
                          onFocus={() => setInstituteDropdownOpen(true)}
                          onBlur={() => setInstituteDropdownOpen(false)}
                          onChange={(event) => {
                            clearVerificationError()
                            const value = event.target.value
                            const selectedInstitute = selectedInstituteRef.current
                            const stillSelected = selectedInstitute !== null &&
                              value.trim().replace(/\s+/g, ' ').toLocaleLowerCase() ===
                              selectedInstitute.name.trim().replace(/\s+/g, ' ').toLocaleLowerCase()
                            setInstituteSearch(value)
                            if (!stillSelected) {
                              selectedInstituteRef.current = null
                              setInstituteId('')
                            }
                            setHighlightedInstituteIndex(0)
                            setInstituteDropdownOpen(true)
                          }}
                          onKeyDown={(event) => {
                            if (event.key === 'ArrowDown') {
                              event.preventDefault()
                              setInstituteDropdownOpen(true)
                              setHighlightedInstituteIndex((index) => Math.min(index + 1, filteredInstitutes.length - 1))
                            } else if (event.key === 'ArrowUp') {
                              event.preventDefault()
                              setHighlightedInstituteIndex((index) => Math.max(index - 1, 0))
                            } else if (event.key === 'Enter' && instituteDropdownOpen && filteredInstitutes[highlightedInstituteIndex]) {
                              event.preventDefault()
                              const selected = filteredInstitutes[highlightedInstituteIndex]
                              selectInstitute(selected.id, selected.name)
                            } else if (event.key === 'Escape') {
                              setInstituteDropdownOpen(false)
                            }
                          }}
                          disabled={!lookups || Boolean(lookupError)}
                        />
                        {instituteDropdownOpen && (
                          <div id="eligibility-university-options" className="eligibility-university-options" role="listbox" aria-label="Universities">
                            {!instituteSearch.trim() ? (
                              <div className="eligibility-university-empty">Type to search universities</div>
                            ) : filteredInstitutes.length === 0 ? (
                              <div className="eligibility-university-empty">No university found</div>
                            ) : filteredInstitutes.map((option, index) => (
                              <div
                                id={`eligibility-university-${option.id}`}
                                key={option.id}
                                className={`eligibility-university-option${highlightedInstituteIndex === index ? ' highlighted' : ''}`}
                                role="option"
                                aria-selected={instituteId === String(option.id)}
                                onPointerDown={(event) => {
                                  event.preventDefault()
                                  selectInstitute(option.id, option.name)
                                }}
                                onMouseEnter={() => setHighlightedInstituteIndex(index)}
                                onClick={() => selectInstitute(option.id, option.name)}
                              >
                                {option.name}
                              </div>
                            ))}
                          </div>
                        )}
                      </div>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Program</span>
                      <select required value={programCategoryId} onChange={(event) => {
                        clearVerificationError()
                        setProgramCategoryId(event.target.value)
                      }} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select program…</option>
                        {lookups?.programCategories.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Batch</span>
                      <select required value={batchYear} onChange={(event) => {
                        clearVerificationError()
                        setBatchYear(event.target.value)
                      }} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select batch…</option>
                        {lookups?.batchYears.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Session</span>
                      <select required value={sessionId} onChange={(event) => {
                        clearVerificationError()
                        setSessionId(event.target.value)
                      }} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select session…</option>
                        {lookups?.sessions.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Completion year</span>
                      <input
                        type="number"
                        min={batchYear ? minimumCompletionYear : 1979}
                        max={currentYear}
                        step={1}
                        required
                        value={completionYear}
                        aria-invalid={Boolean(completionYearError)}
                        aria-describedby={completionYearError ? 'completion-year-error' : undefined}
                        onChange={(event) => {
                          clearVerificationError()
                          setCompletionYear(event.target.value)
                        }}
                      />
                      {completionYearError && <span id="completion-year-error" role="alert">{completionYearError}</span>}
                    </label>
                  </div>
                  {lookupError && <p role="alert">{lookupError}</p>}
                  {!lookups && !lookupError && <p role="status">Loading university and program choices…</p>}
                  {verificationStatus === 'verifying' && <p role="status" className="verification-status">Verifying with AAS, this may take a few seconds...</p>}
                  {submitError && <p role="alert">{submitError}</p>}
                  {submitError && canRetry && <button className="button-secondary" type="button" disabled={isSubmitting || !canAgree} onClick={handleAgree}>Retry</button>}
                </>
              ) : (
                <p className="eligibility-foreign-note">If your university is not NCEAC-accredited, you may continue only if it is an HEC-recognized foreign university.</p>
              )}
            </div>
            <ol className="eligibility-list" start={2}>
              {criteria.slice(1).map((item, index) => (
                <li key={item}>
                  <span className="eligibility-marker" aria-hidden="true">{String.fromCharCode(98 + index)})</span>
                  <p>{item}</p>
                </li>
              ))}
            </ol>
          </>
        ) : (
          <ol className="eligibility-list">
            {criteria.map((item, index) => (
              <li key={item}>
                <span className="eligibility-marker" aria-hidden="true">{String.fromCharCode(97 + index)})</span>
                <p>{item}</p>
              </li>
            ))}
          </ol>
        )}

        <h3 className="eligibility-subheading">Membership fee</h3>
        <dl className="fee-grid">
          {fees.map((fee) => (
            <div key={fee.label} className="fee-item">
              <dt>{fee.label}</dt>
              <dd>{fee.amount}</dd>
            </div>
          ))}
        </dl>

        <div className="modal-actions eligibility-actions">
            <button className="button-secondary" onClick={onClose} disabled={isSubmitting}>Cancel</button>
            <button ref={agreeRef} className="button-primary" disabled={!canAgree || isSubmitting || verificationStatus === 'verifying' || verificationStatus === 'error'} onClick={handleAgree}>
                <CheckCircle2 size={16} /> {verificationStatus === 'verifying' ? 'Verifying with AAS...' : isSubmitting ? 'Starting application…' : 'I agree that I am eligible for this Membership'}
            </button>
        </div>
        {agreeDisabledReasons.length > 0 && (
          <p className="wizard-error" role="status">
            {agreeDisabledReasons.join(' ')}
          </p>
        )}
        {verificationStatus === 'error' && submitError && (
          <p className="wizard-error" role="alert">{submitError}</p>
        )}
      </div>
    </div>
  )
}
