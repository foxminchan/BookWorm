const INFO_SECTIONS = [
  {
    title: "Why Publishers Matter",
    description:
      "Publishing houses do more than distribute books. They curate human expression, and each brings a distinct editorial vision to its authors and readers.",
  },
  {
    title: "Find Your Next Read",
    description:
      "Browse books from your favorite publishers to see what each house publishes and stands for.",
  },
];

export default function PublishersInfoSection() {
  return (
    <div className="grid grid-cols-1 gap-12 border-t border-border/40 pt-16 md:grid-cols-2">
      {INFO_SECTIONS.map((section) => (
        <div key={section.title}>
          <h3 className="mb-4 font-serif text-2xl">{section.title}</h3>
          <p className="leading-relaxed text-muted-foreground">
            {section.description}
          </p>
        </div>
      ))}
    </div>
  );
}
