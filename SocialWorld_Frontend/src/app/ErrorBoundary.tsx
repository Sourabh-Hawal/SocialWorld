import { Component, type ErrorInfo, type ReactNode } from "react";

type ErrorBoundaryProps = { children: ReactNode };
type ErrorBoundaryState = { hasError: boolean };

export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { hasError: false };

  static getDerivedStateFromError(): ErrorBoundaryState {
    return { hasError: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error("SocialWorld UI error", error, info.componentStack);
  }

  render() {
    if (this.state.hasError) {
      return (
        <main role="alert" style={{ maxWidth: "42rem", margin: "4rem auto", padding: "2rem" }}>
          <p style={{ color: "var(--sw-secondary)", fontWeight: 800, letterSpacing: ".08em", textTransform: "uppercase" }}>SocialWorld</p>
          <h1>Something went wrong.</h1>
          <p>Reload this page to return to the SocialWorld workspace.</p>
          <button type="button" onClick={() => window.location.reload()}>Reload</button>
        </main>
      );
    }
    return this.props.children;
  }
}
