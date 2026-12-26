import EligibilitySection from "@/features/content/returns/eligibility-section";
import FaqSection from "@/features/content/returns/faq-section";
import PolicyOverview from "@/features/content/returns/policy-overview";
import TimelineSection from "@/features/content/returns/timeline-section";
import CtaSection from "@/features/content/shared/cta-section";
import HeroSection from "@/features/content/shared/hero-section";

export default function ReturnsPage() {
  return (
    <div className="grow">
      <HeroSection
        title="Hassle-Free Returns"
        description="Not satisfied with your purchase? We make returns simple and straightforward."
      />
      <PolicyOverview />
      <EligibilitySection />
      <TimelineSection />
      <FaqSection />
      <CtaSection
        title="Need help with a return?"
        description="Our customer support team is here to make the process as smooth as possible."
        href="mailto:support@bookworm.com"
        label="Contact Our Support Team"
      />
    </div>
  );
}
