import HeroSection from "@/features/content/shared/hero-section";
import DamagedPackages from "@/features/content/shipping/damaged-packages";
import DeliveryInformation from "@/features/content/shipping/delivery-information";
import FaqSection from "@/features/content/shipping/faq-section";
import FreeShippingBanner from "@/features/content/shipping/free-shipping-banner";
import ShippingOptions from "@/features/content/shipping/shipping-options";

export default function ShippingPage() {
  return (
    <div className="grow">
      <HeroSection
        title="Fast, Reliable Shipping"
        description="We're committed to getting your books to your doorstep quickly and safely. Free shipping on orders over $50."
      />
      <FreeShippingBanner />
      <ShippingOptions />
      <DeliveryInformation />
      <DamagedPackages />
      <FaqSection />
    </div>
  );
}
