import { BriefcaseBusiness, X } from 'lucide-react'

export function CpEligibilityDialog({
    isOpen,
    onApplyForCp,
    onContinueWithCg,
    onClose,
    isLoading = false,
    error,
}: {
    isOpen: boolean
    onApplyForCp: () => void
    onContinueWithCg: () => void
    onClose: () => void
    isLoading?: boolean
    error?: string
}) {
    if (!isOpen) return null

    return (
        <div className="modal-backdrop modal-backdrop-dark" onClick={isLoading ? undefined : onClose}>
            <div
                className="application-modal cp-eligibility-modal"
                role="dialog"
                aria-modal="true"
                aria-labelledby="cp-eligibility-title"
                onClick={(event) => event.stopPropagation()}
            >
                <div className="modal-top">
                    <span className="modal-icon"><BriefcaseBusiness size={20} /></span>
                    <button type="button" className="icon-button modal-close" onClick={onClose} disabled={isLoading} aria-label="Close eligibility information"><X size={18} /></button>
                </div>
                <h2 id="cp-eligibility-title">You are eligible for CP!</h2>
                <p className="modal-intro">Based on your experience, you can apply for Computing Professional membership.</p>

                <div className="cp-eligibility-message">
                    <p>You have <strong>5 or more years</strong> of relevant computing experience, making you eligible for the Computing Professional category. Would you like to switch to CP, or continue with Computing Graduate?</p>
                </div>
                <div className="cp-eligibility-details">
                    <p><strong>Computing Professional (CP):</strong> For experienced computing professionals.</p>
                    <p><strong>Computing Graduate (CG):</strong> For graduates of accredited computing programmes.</p>
                </div>

                {error && <p className="dialog-submit-error" role="alert">{error}</p>}

                <div className="modal-actions cp-eligibility-actions">
                    <button type="button" className="button-secondary" onClick={onApplyForCp} disabled={isLoading}>{isLoading ? 'Please wait…' : 'Apply for CP'}</button>
                    <button type="button" className="button-primary" onClick={onContinueWithCg} disabled={isLoading}>{isLoading ? 'Please wait…' : 'Continue with CG'}</button>
                </div>
            </div>
        </div>
    )
}
