import MissionSection from "@/features/content/about/mission-section";
import TimelineSection from "@/features/content/about/timeline-section";
import ValuesSection from "@/features/content/about/values-section";
import CtaSection from "@/features/content/shared/cta-section";
import HeroSection from "@/features/content/shared/hero-section";

export default function AboutPage() {
  return (
    <div className="grow">
      <HeroSection
        title="The story behind BookWorm"
        description="We believe every reader deserves to discover their next great read. BookWorm was born from a simple passion: connecting people with stories that change lives."
      />
      <MissionSection />
      <ValuesSection />
      <TimelineSection />
      <CtaSection
        title="Get In Touch"
        description="Have questions or want to share your reading journey with us? We'd love to hear from you."
        href="mailto:support@bookworm.com"
        label="Get In Touch"
      />
    </div>
  );
}
