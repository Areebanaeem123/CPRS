'use client'

import { useEffect, useState } from 'react'
import { ArrowLeft, Printer } from 'lucide-react'
import { getCgFeeChallan, type CgFeeChallan } from './api'

const show = (value: string | number | null | undefined) => String(value ?? '').trim() || '—'

const printedDate = () =>
    new Date().toLocaleString('en-GB', {
        day: '2-digit', month: 'short', year: 'numeric',
        hour: '2-digit', minute: '2-digit', hour12: true,
    })

const css = `
.ch-page { min-height: 100vh; background: #eef2f2; padding: 16px; overflow-x: auto; }
.ch-toolbar { width: 760px; margin: 0 auto 12px; display: flex; justify-content: space-between; }
.ch-sheet { width: 760px; margin: 0 auto; padding: 16px 8px; background: #fff; color: #000;
  display: grid; grid-template-columns: 1fr 1fr; font: 10px/1.3 'Times New Roman', serif; }
.ch-sheet * { box-sizing: border-box; margin: 0; padding: 0; color: #000; font-family: 'Times New Roman', serif; }
.ch-slot { padding: 0 12px; }
.ch-slot + .ch-slot { border-left: 1px dashed #000; }
.ch-copy { border: 1px solid #000; text-align: center; padding-bottom: 12px; }
.ch-head { display: grid; grid-template-columns: 46px 1fr 64px; align-items: center; padding: 10px 6px 0; font-size: 8px; }
.ch-head .ch-hec { width: 40px; height: 45px; }
.ch-head .ch-nceac { width: 60px; height: 60px; }
.ch-title { padding: 4px 0; font-size: 10px; }
.ch-banks { display: grid; grid-template-columns: 1fr 1fr; border-top: 1px solid #000; border-bottom: 1px solid #000; }
.ch-banks > div { padding: 4px 2px; }
.ch-banks > div + div { border-left: 1px solid #000; }
.ch-bank-head { display: flex; align-items: center; gap: 3px; font-weight: bold; text-align: left; }
.ch-bank-head img { width: 23px; height: 23px; }
.ch-bank-head img.ch-box { width: 15px; height: 15px; }
.ch-sheet .ch-red, .ch-sheet .ch-red * { color: #f00; }
.ch-block { border-bottom: 1px solid #000; padding: 3px 6px; }
.ch-particulars { text-align: left; padding: 6px 12px 0; }
.ch-sheet table { width: 100%; border-collapse: collapse; margin-top: 3px; table-layout: fixed; }
.ch-sheet table th, .ch-sheet table td { border: 1px solid #777; padding: 3px 4px; height: auto;
  text-align: left; vertical-align: middle; font-size: 10px; line-height: 1.3;
  text-transform: none; letter-spacing: 0; background: #fff; overflow-wrap: anywhere; }
.ch-sheet table th { width: 38%; font-weight: bold; }
.ch-sheet table td { font-weight: normal; }
.ch-fee { text-align: left; padding: 24px 12px 0; }
.ch-fee-row { display: grid; grid-template-columns: 34% 1fr; margin-top: 2px; }
.ch-signs { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; padding: 48px 12px 0; }
.ch-signs span { border-top: 1px solid #000; padding-top: 4px; }
@media print {
  @page { size: A4 portrait; margin: 8mm; }
  .ch-page { padding: 0; min-height: 0; background: #fff; overflow: visible; }
  .ch-toolbar { display: none; }
  .ch-sheet { width: 100%; padding: 0; print-color-adjust: exact; -webkit-print-color-adjust: exact; }
  .ch-slot { padding: 0 6px; }
}
`

export default function FeeChallanPage() {
    const [challan, setChallan] = useState<CgFeeChallan | null>(null)
    const [isLoading, setIsLoading] = useState(true)
    const [error, setError] = useState('')
    const [printedOn] = useState(printedDate)

    useEffect(() => {
        let active = true
        getCgFeeChallan()
            .then((data) => { if (active) setChallan(data) })
            .catch((reason: unknown) => {
                if (active) setError(reason instanceof Error ? reason.message : 'Unable to load the fee challan.')
            })
            .finally(() => { if (active) setIsLoading(false) })
        return () => { active = false }
    }, [])

    if (isLoading) {
        return <main className="challan-page-state" role="status">Loading fee challan…</main>
    }

    if (error || !challan) {
        return (
            <main className="challan-page-state">
                <p role="alert">{error || 'No accepted fee challan is available for this account.'}</p>
                <a className="button-secondary" href="/">Back to Overview</a>
            </main>
        )
    }

    const bankName = (challan as { bankName?: string | null }).bankName

    const rows: [string, string][] = [
        ['Challan #', challan.bankDetailId ? `CH-${challan.bankDetailId}` : '—'],
        ['Challan Type', 'Membership Card'],
        ['Applicant’s Name', show(challan.applicantName)],
        ['CNIC/Passport', show(challan.applicantIdentity)],
        ['Application ID', `AP-${challan.applicationId}`],
        ['Membership Type', show(challan.membershipType)],
        ['Duration', show(challan.duration)],
    ]

    return (
        <main className="ch-page">
            <style>{css}</style>
            <div className="ch-toolbar">
                <a className="button-secondary" href="/"><ArrowLeft size={16} /> Back</a>
                <button className="button-primary" type="button" onClick={() => window.print()}>
                    <Printer size={16} /> Print / Save as PDF
                </button>
            </div>

            <div className="ch-sheet">
                {['Bank Copy', 'Applicant Copy'].map((copy) => (
                    <div className="ch-slot" key={copy}>
                        <article className="ch-copy">
                            <header className="ch-head">
                                <img className="ch-hec" src="https://nceac.org.pk/img/HEC%20Clean.png" alt="HEC logo" />
                                <div>
                                    Higher Education Commission Pakistan<br />
                                    National Computing Education Accreditation Council
                                </div>
                                <img className="ch-nceac" src="https://nceac.org.pk/img/NCEAC%20Clean.png" alt="NCEAC logo" />
                            </header>

                            <div className="ch-title"><b>{copy}</b><br />NCEAC Challan</div>

                            <section className="ch-banks">
                                <div>
                                    <div className="ch-bank-head">
                                        <img className="ch-box" src="/challan/CheckBox.png" alt="" />
                                        <img src="/challan/alfalah-1.png" alt="" />
                                        {show(bankName)}
                                    </div>
                                    <b>Alfalah Transact</b><br />
                                    Transaction Banking Service<br />
                                    <b>Transaction To Be Processed Through Alfalah Transact</b>
                                </div>
                                <div>
                                    <div className="ch-bank-head">
                                        <img className="ch-box" src="/challan/CheckBox.png" alt="" />
                                        <img src="/challan/Askari-Bank%20Logo2.jpg" alt="" />
                                        Askari Bank
                                    </div>
                                    Askari Bank Limited<br />
                                    Transaction Banking Service<br />
                                    <b>Acceptable at any Askari Bank Branch - ACMS</b>
                                </div>
                            </section>

                            <div className="ch-block ch-red">
                                <b>Customer Code : NCEAC</b><br />
                                <small>
                                    I/We agree to be bound by the Terms &amp; Conditions relating to the Cash as per
                                    pro forma currently prevalent at respective Bank. A copy of the prevailing Terms
                                    and Condition may be obtained at any respective Bank Branch.
                                </small>
                            </div>

                            <div className="ch-block">
                                <b><u>Mode of Payment</u></b><br />
                                <b>Cash Only</b>
                            </div>

                            <section className="ch-particulars">
                                <b>Application Particulars:</b> ({printedOn})
                                <table>
                                    <tbody>
                                        {rows.map(([label, value]) => (
                                            <tr key={label}><th>{label}</th><td>{value}</td></tr>
                                        ))}
                                    </tbody>
                                </table>
                            </section>

                            <section className="ch-fee">
                                <b>Fee Particulars</b>
                                <div className="ch-fee-row">
                                    <span>Amount (PKR):</span>
                                    <span>{show(challan.amount)} <span className="ch-red">(Non-Refundable/Non-Transferable)</span></span>
                                </div>
                                <div className="ch-fee-row">
                                    <span>In Words (PKR):</span>
                                    <span>{show(challan.amountInWords)}</span>
                                </div>
                            </section>

                            <footer className="ch-signs">
                                <span>Applicant Signature</span>
                                <span>Bank Officer Sign &amp; Stamp</span>
                            </footer>
                        </article>
                    </div>
                ))}
            </div>
        </main>
    )
}