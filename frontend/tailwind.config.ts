import type { Config } from "tailwindcss";

export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        forest: {
          DEFAULT: "#1F3B2D",
          dark: "#162A20",
          light: "#2A4E3C",
        },
        gold: {
          DEFAULT: "#B8955A",
          light: "#D1B584",
          dark: "#94743E",
        },
        ivory: {
          DEFAULT: "#F7F3EA",
          warm: "#EFE9DC",
          paper: "#FCFBF8",
        },
        charcoal: {
          DEFAULT: "#26221D",
          muted: "#5A534A",
          subtle: "#8A8175",
        },
      },
      fontFamily: {
        serif: ['"Cormorant Garamond"', "Georgia", "serif"],
        sans: ['"Source Sans 3"', "system-ui", "sans-serif"],
      },
      borderRadius: {
        sm: "2px",
        DEFAULT: "3px",
        md: "4px",
      },
    },
  },
  plugins: [],
} satisfies Config;
