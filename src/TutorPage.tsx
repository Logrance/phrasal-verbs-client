import { AuthProvider } from "./AuthContext";
import App from "./App";

/** Loaded on demand, because it is the only part that needs Firebase. */
export default function TutorPage() {
  return (
    <AuthProvider>
      <App />
    </AuthProvider>
  );
}
