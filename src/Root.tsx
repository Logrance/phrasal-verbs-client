import {
  Component,
  lazy,
  Suspense,
  useSyncExternalStore,
  type ReactNode,
} from "react";
import PracticePage from "./practice/PracticePage";

const TutorPage = lazy(() => import("./TutorPage"));

function onHashChange(callback: () => void) {
  window.addEventListener("hashchange", callback);
  return () => window.removeEventListener("hashchange", callback);
}

const notice =
  "min-h-screen bg-slate-900 text-white flex flex-col items-center justify-center gap-4 p-4 text-center";

/** Firebase throws while loading if its settings are missing. */
class TutorBoundary extends Component<
  { children: ReactNode },
  { failed: boolean }
> {
  state = { failed: false };

  static getDerivedStateFromError() {
    return { failed: true };
  }

  render() {
    if (!this.state.failed) return this.props.children;
    return (
      <div className={notice}>
        <p>The tutor could not start. Check the Firebase settings in .env.</p>
        <a href="#/">Back to sentence practice</a>
      </div>
    );
  }
}

export default function Root() {
  const hash = useSyncExternalStore(onHashChange, () => window.location.hash);

  if (hash !== "#/chat") return <PracticePage />;
  return (
    <TutorBoundary>
      <Suspense fallback={<div className={notice}>Loading…</div>}>
        <TutorPage />
      </Suspense>
    </TutorBoundary>
  );
}
