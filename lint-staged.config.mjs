import path from "node:path";

export default {
  "src/frontend/ActionIn/**/*.{ts,html,css,scss,json}": "prettier --write",
  "src/backend/ActionIn/**/*.cs": (files) => {
    const relative = files.map(
      (file) => `"${path.relative(process.cwd(), file)}"`,
    );
    return `dotnet format src/backend/ActionIn/ActionIn.slnx --include ${relative.join(" ")}`;
  },
};
