import { Analytics } from '@vercel/analytics/next'
import type { Metadata, Viewport } from 'next'
import '../src/styles.css'

export const metadata: Metadata = {
  title: 'CPRS — Computing Professionals Registration System',
  description: 'CPRS — Computing Professionals Registration System.',
}

export const viewport: Viewport = {
  colorScheme: 'light',
  themeColor: '#f4f7f8',
}

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode
}>) {
  return (
    <html lang="en">
      <body>
        {children}
        {process.env.NODE_ENV === 'production' && <Analytics />}
      </body>
    </html>
  )
}
