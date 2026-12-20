import { CheckCircle2 } from "lucide-react";

type ConfirmationHeaderProps = {
  orderId: string;
};

export default function ConfirmationHeader({
  orderId,
}: Readonly<ConfirmationHeaderProps>) {
  return (
    <div className="mb-24 space-y-8 text-center">
      <div className="flex justify-center">
        <div className="relative">
          <div className="flex size-24 animate-pulse items-center justify-center rounded-full bg-primary/10 motion-reduce:animate-none">
            <CheckCircle2 className="size-12 animate-in text-primary duration-200 zoom-in motion-reduce:animate-none" />
          </div>
        </div>
      </div>

      <div className="space-y-4">
        <h1 className="font-serif text-6xl font-medium tracking-tight text-balance text-foreground md:text-7xl">
          Order Confirmed
        </h1>
        <p className="font-serif text-xl leading-relaxed font-light text-muted-foreground md:text-2xl">
          Your books are on their way to you
        </p>
      </div>

      <div className="pt-8">
        <p className="mb-2 text-sm tracking-widest text-muted-foreground uppercase">
          Order Number
        </p>
        <p className="font-serif text-3xl font-medium text-foreground tabular-nums">
          #{orderId.slice(0, 8).toUpperCase()}
        </p>
      </div>
    </div>
  );
}
